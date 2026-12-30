using Microsoft.Extensions.DependencyInjection;
using ZeroAlloc.Authorization;
using ZeroAlloc.Authorization.Generated;
using ZeroAlloc.Results;

namespace ZeroAlloc.Authorization.Tests;

/// <summary>
/// An authorizer with exactly one [RequirePolicy] returns the policy's own ValueTask instead of
/// awaiting it in an async method. These pin the outcomes an async method gave, so the forwarding
/// form must give the same: a synchronous throw comes back as a faulted ValueTask, a synchronous
/// OperationCanceledException as a canceled one carrying the original instance, and the policy's
/// own faulted, canceled and failure results pass through unchanged.
/// </summary>
public class SinglePolicyForwardingParityTests
{
    private static AuthorizerFor<T> Resolve<T>()
    {
        var services = new ServiceCollection();
        services.AddZeroAllocAuthorization();
        return services.BuildServiceProvider().CreateScope().ServiceProvider
            .GetRequiredService<AuthorizerFor<T>>();
    }

    // The call itself must not throw: the old async method never threw synchronously.
    private static ValueTask<UnitResult<AuthorizationFailure>> Call<T>()
        => Resolve<T>().EvaluateAsync(AnonymousSecurityContext.Instance);

    [Fact]
    public async Task PolicyThrowsSynchronously_IsAFaultedValueTask()
    {
        var vt = Call<ParitySyncThrowRequest>();
        Assert.True(vt.IsFaulted);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () => await vt);
        Assert.Same(ParityState.SyncThrown, ex);
    }

    [Fact]
    public async Task ConstructorThrows_IsAFaultedValueTask()
    {
        var vt = Call<ParityCtorThrowRequest>();
        Assert.True(vt.IsFaulted);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () => await vt);
        Assert.Equal("ctor", ex.Message);
    }

    [Fact]
    public async Task PolicyThrowsOperationCanceled_IsACanceledValueTaskWithTheSameInstance()
    {
        var vt = Call<ParitySyncOceRequest>();
        Assert.True(vt.IsCanceled);
        var ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await vt);
        Assert.Same(ParityState.SyncOce, ex);
    }

    [Fact]
    public async Task PolicyTaskFaults_IsAFaultedValueTask()
    {
        var vt = Call<ParityFaultedTaskRequest>();
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () => await vt);
        Assert.Same(ParityState.TaskFault, ex);
    }

    [Fact]
    public async Task PolicyTaskIsCanceled_IsACanceledValueTask()
    {
        var vt = Call<ParityCanceledTaskRequest>();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await vt);
        Assert.True(vt.IsCanceled);
    }

    [Fact]
    public async Task FailureResult_PassesThroughUnchanged()
    {
        var result = await Call<ParityDenyRequest>();
        Assert.True(result.IsFailure);
        Assert.Equal("parity.deny", result.Error.Code);
        Assert.Equal("parity-reason", result.Error.Reason);
    }

    [Fact]
    public async Task PendingPolicy_CompletesWithThePolicysResult()
    {
        ParityState.Gate = new TaskCompletionSource<UnitResult<AuthorizationFailure>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var vt = Call<ParityPendingRequest>();
        Assert.False(vt.IsCompleted);
        ParityState.Gate.SetResult(new AuthorizationFailure("parity.late", "late"));
        var result = await vt;
        Assert.Equal("parity.late", result.Error.Code);
    }

    [Fact]
    public async Task CancellationToken_ReachesTheSinglePolicy()
    {
        using var cts = new CancellationTokenSource();
        var authorizer = Resolve<ParityTokenRequest>();
        ParityState.SeenToken = default;
        await authorizer.EvaluateAsync(AnonymousSecurityContext.Instance, cts.Token);
        Assert.Equal(cts.Token, ParityState.SeenToken);
    }
}

internal static class ParityState
{
    public static readonly InvalidOperationException SyncThrown = new("sync");
    public static readonly OperationCanceledException SyncOce = new("oce");
    public static readonly InvalidOperationException TaskFault = new("task");
    public static TaskCompletionSource<UnitResult<AuthorizationFailure>> Gate = new();
    public static CancellationToken SeenToken;
}

[Policy("ParitySyncThrow")]
internal sealed class ParitySyncThrowPolicy : IAuthorizationPolicy
{
    public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, CancellationToken ct = default)
        => throw ParityState.SyncThrown;
}

[Policy("ParityCtorThrow")]
internal sealed class ParityCtorThrowPolicy : IAuthorizationPolicy
{
    public ParityCtorThrowPolicy() => throw new InvalidOperationException("ctor");

    public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, CancellationToken ct = default)
        => new(UnitResult<AuthorizationFailure>.Success());
}

[Policy("ParitySyncOce")]
internal sealed class ParitySyncOcePolicy : IAuthorizationPolicy
{
    public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, CancellationToken ct = default)
        => throw ParityState.SyncOce;
}

[Policy("ParityFaultedTask")]
internal sealed class ParityFaultedTaskPolicy : IAuthorizationPolicy
{
    public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, CancellationToken ct = default)
        => new(Task.FromException<UnitResult<AuthorizationFailure>>(ParityState.TaskFault));
}

[Policy("ParityCanceledTask")]
internal sealed class ParityCanceledTaskPolicy : IAuthorizationPolicy
{
    public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, CancellationToken ct = default)
        => new(Task.FromCanceled<UnitResult<AuthorizationFailure>>(new CancellationToken(true)));
}

[Policy("ParityDeny")]
internal sealed class ParityDenyPolicy : IAuthorizationPolicy
{
    public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, CancellationToken ct = default)
        => new(new AuthorizationFailure("parity.deny", "parity-reason"));
}

[Policy("ParityPending")]
internal sealed class ParityPendingPolicy : IAuthorizationPolicy
{
    public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, CancellationToken ct = default)
        => new(ParityState.Gate.Task);
}

[Policy("ParityToken")]
internal sealed class ParityTokenPolicy : IAuthorizationPolicy
{
    public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, CancellationToken ct = default)
    {
        ParityState.SeenToken = ct;
        return new(UnitResult<AuthorizationFailure>.Success());
    }
}

[RequirePolicy("ParitySyncThrow")] internal sealed record ParitySyncThrowRequest;
[RequirePolicy("ParityCtorThrow")] internal sealed record ParityCtorThrowRequest;
[RequirePolicy("ParitySyncOce")] internal sealed record ParitySyncOceRequest;
[RequirePolicy("ParityFaultedTask")] internal sealed record ParityFaultedTaskRequest;
[RequirePolicy("ParityCanceledTask")] internal sealed record ParityCanceledTaskRequest;
[RequirePolicy("ParityDeny")] internal sealed record ParityDenyRequest;
[RequirePolicy("ParityPending")] internal sealed record ParityPendingRequest;
[RequirePolicy("ParityToken")] internal sealed record ParityTokenRequest;
