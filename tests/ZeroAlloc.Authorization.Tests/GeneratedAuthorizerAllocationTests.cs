using Microsoft.Extensions.DependencyInjection;
using ZeroAlloc.Authorization;
using ZeroAlloc.Authorization.Generated;
using ZeroAlloc.Results;
using ZeroAlloc.TestHelpers;

namespace ZeroAlloc.Authorization.Tests;

/// <summary>
/// What the GENERATED <c>AuthorizerFor&lt;T&gt;</c> allocates per call, exactly. The older gates in
/// <see cref="AllocationBudgetTests"/> measure a hand-written policy; these go through the
/// generated dispatcher, on the deny paths and for policies that do not complete synchronously.
/// Pending policies return a task of a <see cref="TaskCompletionSource{TResult}"/> that is
/// completed after the measurement; the returned ValueTasks go into a pre-sized ring so the gate
/// itself allocates nothing. Allocations are counted on the calling thread only.
/// </summary>
public class GeneratedAuthorizerAllocationTests
{
    private const int Iterations = 1_000;

    // The gate makes as many calls as it needs to see a stable figure, so the number of calls is
    // not known up front: about 5,000 for the gate in TestHelpers 1.7.3. The buffer keeps every
    // call, so each one is awaited before the provider is disposed, and its failure would show.
    private const int Capacity = 32_768;

    private static readonly ISecurityContext Ctx = AnonymousSecurityContext.Instance;

    // Per-call figures on 64-bit, net10.0 Release.
    //
    // Deny, allow, AND chains: the failure is a struct and the ValueTask completes synchronously.
    private const int NoAllocation = 0;

    // Any-of, every policy denies: the combined reason is an interpolated string,
    // "[GateDeny1: gate-deny-1] OR [GateDeny2: gate-deny-2]", 52 chars, so one string of 128 B.
    // It cannot be formatted lazily without a new public member on AuthorizationFailure.
    private const int AnyOfAllFail = 128;

    // One policy that has not completed: the authorizer returns the policy's own ValueTask, so the
    // call allocates nothing. Was 192 B, the async state machine box.
    private const int PendingSingle = 0;

    // A chain with a pending policy: the generated async method suspends, so the call allocates
    // its state machine box, 192 B. The box is the same for any chain length, because the locals
    // of every policy live in the one generated method.
    private const int PendingChain = 192;
    private const int PendingBoth = 192;

    private static AuthorizerFor<T> Resolve<T>(out IServiceScope scope, out ServiceProvider sp)
    {
        var services = new ServiceCollection();
        services.AddZeroAllocAuthorization();
        sp = services.BuildServiceProvider();
        scope = sp.CreateScope();
        return scope.ServiceProvider.GetRequiredService<AuthorizerFor<T>>();
    }

    private static void Sync<T>(bool expectFailure, int budget, string label)
    {
        var authorizer = Resolve<T>(out var scope, out var sp);
        using (sp)
        using (scope)
        {
            var first = authorizer.EvaluateAsync(Ctx);
            Assert.True(first.IsCompletedSuccessfully, $"{label}: must complete synchronously");
            Assert.Equal(expectFailure, first.Result.IsFailure);

            ValueTask<UnitResult<AuthorizationFailure>> sink = default;
            var bytes = AllocationGate.MeasureBytesPerCall(Iterations, () => sink = authorizer.EvaluateAsync(Ctx));
            GC.KeepAlive(sink);
            Assert.True(bytes == budget, $"{label}: expected {budget} B per call, measured {bytes} B");
        }
    }

    private static async Task Pending<T>(int budget, string label)
    {
        GatePending.Reset();
        var authorizer = Resolve<T>(out var scope, out var sp);
        using (sp)
        using (scope)
        {
            var tasks = new ValueTask<UnitResult<AuthorizationFailure>>[Capacity];
            var next = 0;
            var bytes = AllocationGate.MeasureBytesPerCall(
                Iterations, () => tasks[next++] = authorizer.EvaluateAsync(Ctx));

            Assert.True(bytes == budget, $"{label}: expected {budget} B per call, measured {bytes} B");
            Assert.All(tasks.Take(next), t => Assert.False(t.IsCompleted));
            GatePending.Complete();
            for (var i = 0; i < next; i++)
            {
                Assert.True((await tasks[i].ConfigureAwait(false)).IsSuccess);
            }
        }
    }

    [Fact]
    public void Deny_SinglePolicy() => Sync<GateDenySingleRequest>(true, NoAllocation, "deny, single policy");

    [Fact]
    public void Deny_AndChain_FirstDenies() => Sync<GateAndFirstDeniesRequest>(true, NoAllocation, "AND chain, first denies");

    [Fact]
    public void Deny_AndChain_LastDenies() => Sync<GateAndLastDeniesRequest>(true, NoAllocation, "AND chain, last denies");

    [Fact]
    public void Deny_AnyOf_AllFail() => Sync<GateAnyAllFailRequest>(true, AnyOfAllFail, "any-of, all fail");

    [Fact]
    public void Allow_AndChain() => Sync<GateAndAllowRequest>(false, NoAllocation, "AND chain, allow");

    [Fact]
    public Task Pending_SinglePolicy() => Pending<GatePendingSingleRequest>(PendingSingle, "pending, single policy");

    [Fact]
    public Task Pending_Chain_LastPending() => Pending<GatePendingChainRequest>(PendingChain, "pending, allow then pending");

    [Fact]
    public Task Pending_Chain_BothPending() => Pending<GatePendingBothRequest>(PendingBoth, "pending, two pending policies");
}

internal static class GatePending
{
    public static TaskCompletionSource<UnitResult<AuthorizationFailure>> First = New();
    public static TaskCompletionSource<UnitResult<AuthorizationFailure>> Second = New();

    public static void Reset() { First = New(); Second = New(); }

    public static void Complete()
    {
        First.SetResult(UnitResult<AuthorizationFailure>.Success());
        Second.SetResult(UnitResult<AuthorizationFailure>.Success());
    }

    private static TaskCompletionSource<UnitResult<AuthorizationFailure>> New()
        => new(TaskCreationOptions.RunContinuationsAsynchronously);
}

[Policy("GateDeny1")]
internal sealed class GateDeny1Policy : IAuthorizationPolicy
{
    public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, CancellationToken ct = default)
        => new(new AuthorizationFailure("gate.deny.1", "gate-deny-1"));
}

[Policy("GateDeny2")]
internal sealed class GateDeny2Policy : IAuthorizationPolicy
{
    public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, CancellationToken ct = default)
        => new(new AuthorizationFailure("gate.deny.2", "gate-deny-2"));
}

[Policy("GateAllow1")]
internal sealed class GateAllow1Policy : IAuthorizationPolicy
{
    public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, CancellationToken ct = default)
        => new(UnitResult<AuthorizationFailure>.Success());
}

[Policy("GateAllow2")]
internal sealed class GateAllow2Policy : IAuthorizationPolicy
{
    public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, CancellationToken ct = default)
        => new(UnitResult<AuthorizationFailure>.Success());
}

[Policy("GatePending1")]
internal sealed class GatePending1Policy : IAuthorizationPolicy
{
    public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, CancellationToken ct = default)
        => new(GatePending.First.Task);
}

[Policy("GatePending2")]
internal sealed class GatePending2Policy : IAuthorizationPolicy
{
    public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, CancellationToken ct = default)
        => new(GatePending.Second.Task);
}

[RequirePolicy("GateDeny1")]
internal sealed record GateDenySingleRequest;

[RequirePolicy("GateDeny1")]
[RequirePolicy("GateAllow1")]
internal sealed record GateAndFirstDeniesRequest;

[RequirePolicy("GateAllow1")]
[RequirePolicy("GateDeny1")]
internal sealed record GateAndLastDeniesRequest;

[RequireAnyPolicy("GateDeny1", "GateDeny2")]
internal sealed record GateAnyAllFailRequest;

[RequirePolicy("GateAllow1")]
[RequirePolicy("GateAllow2")]
internal sealed record GateAndAllowRequest;

[RequirePolicy("GatePending1")]
internal sealed record GatePendingSingleRequest;

[RequirePolicy("GateAllow1")]
[RequirePolicy("GatePending1")]
internal sealed record GatePendingChainRequest;

[RequirePolicy("GatePending1")]
[RequirePolicy("GatePending2")]
internal sealed record GatePendingBothRequest;
