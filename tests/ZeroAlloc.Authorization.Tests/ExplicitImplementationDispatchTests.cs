using Microsoft.Extensions.DependencyInjection;
using ZeroAlloc.Authorization;
using ZeroAlloc.Authorization.Generated;
using ZeroAlloc.Results;

namespace ZeroAlloc.Authorization.Tests;

/// <summary>
/// The generated dispatcher types each policy local as the policy class and calls through the
/// interface. A policy that implements the interface explicitly has no public EvaluateAsync on its
/// class, so these must still compile and dispatch, for every arity, in AND and any-of groups, and
/// for a policy named twice in one authorizer.
/// </summary>
public class ExplicitImplementationDispatchTests
{
    private static AuthorizerFor<T> Resolve<T>()
    {
        var services = new ServiceCollection();
        services.AddZeroAllocAuthorization();
        return services.BuildServiceProvider().CreateScope().ServiceProvider
            .GetRequiredService<AuthorizerFor<T>>();
    }

    [Fact]
    public async Task Explicit_Arity0_Allows()
        => Assert.True((await Resolve<ExplicitRequest0>().EvaluateAsync(AnonymousSecurityContext.Instance)).IsSuccess);

    [Fact]
    public async Task Explicit_Arity2_And_Arity3_PassTheLiterals()
    {
        var result = await Resolve<ExplicitRequestN>().EvaluateAsync(AnonymousSecurityContext.Instance);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Explicit_Arity2_Denies_WhenArgumentsDiffer()
    {
        var result = await Resolve<ExplicitRequest2Deny>().EvaluateAsync(AnonymousSecurityContext.Instance);
        Assert.True(result.IsFailure);
        Assert.Equal("explicit.two", result.Error.Code);
    }

    [Fact]
    public async Task Explicit_InAnyOf_FallsThroughToTheSecond()
        => Assert.True((await Resolve<ExplicitAnyRequest>().EvaluateAsync(AnonymousSecurityContext.Instance)).IsSuccess);

    [Fact]
    public async Task SamePolicyTwice_BothCallsDispatch()
    {
        ExplicitCountingPolicy.Calls = 0;
        var result = await Resolve<TwiceRequest>().EvaluateAsync(AnonymousSecurityContext.Instance);
        Assert.True(result.IsSuccess);
        Assert.Equal(2, ExplicitCountingPolicy.Calls);
    }
}

[Policy("ExplicitZero")]
internal sealed class ExplicitZeroPolicy : IAuthorizationPolicy
{
    ValueTask<UnitResult<AuthorizationFailure>> IAuthorizationPolicy.EvaluateAsync(
        ISecurityContext ctx, CancellationToken ct)
        => new(UnitResult<AuthorizationFailure>.Success());
}

[Policy("ExplicitDenyZero")]
internal sealed class ExplicitDenyZeroPolicy : IAuthorizationPolicy
{
    ValueTask<UnitResult<AuthorizationFailure>> IAuthorizationPolicy.EvaluateAsync(
        ISecurityContext ctx, CancellationToken ct)
        => new(new AuthorizationFailure("explicit.zero", "no"));
}

[Policy("ExplicitTwo")]
internal sealed class ExplicitTwoPolicy : IAuthorizationPolicy<int, string>
{
    ValueTask<UnitResult<AuthorizationFailure>> IAuthorizationPolicy<int, string>.EvaluateAsync(
        ISecurityContext ctx, int arg1, string arg2, CancellationToken ct)
        => new(arg1 == 7 && string.Equals(arg2, "x", StringComparison.Ordinal)
            ? UnitResult<AuthorizationFailure>.Success()
            : new AuthorizationFailure("explicit.two", "no"));
}

[Policy("ExplicitThree")]
internal sealed class ExplicitThreePolicy : IAuthorizationPolicy<int, string, bool>
{
    ValueTask<UnitResult<AuthorizationFailure>> IAuthorizationPolicy<int, string, bool>.EvaluateAsync(
        ISecurityContext ctx, int arg1, string arg2, bool arg3, CancellationToken ct)
        => new(arg1 == 1 && string.Equals(arg2, "y", StringComparison.Ordinal) && arg3
            ? UnitResult<AuthorizationFailure>.Success()
            : new AuthorizationFailure("explicit.three", "no"));
}

[Policy("ExplicitCounting")]
internal sealed class ExplicitCountingPolicy : IAuthorizationPolicy
{
    public static int Calls;

    ValueTask<UnitResult<AuthorizationFailure>> IAuthorizationPolicy.EvaluateAsync(
        ISecurityContext ctx, CancellationToken ct)
    {
        Calls++;
        return new(UnitResult<AuthorizationFailure>.Success());
    }
}

[RequirePolicy("ExplicitZero")]
internal sealed record ExplicitRequest0;

[RequirePolicy("ExplicitTwo", 7, "x")]
[RequirePolicy("ExplicitThree", 1, "y", true)]
internal sealed record ExplicitRequestN;

[RequirePolicy("ExplicitTwo", 1, "x")]
internal sealed record ExplicitRequest2Deny;

[RequireAnyPolicy("ExplicitDenyZero", "ExplicitZero")]
internal sealed record ExplicitAnyRequest;

[RequirePolicy("ExplicitCounting")]
[RequirePolicy("ExplicitCounting")]
internal sealed record TwiceRequest;
