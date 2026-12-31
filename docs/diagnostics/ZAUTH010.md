---
id: zauth010
title: ZAUTH010
sidebar_position: 10
---

# ZAUTH010 — [Policy] class is generic

## Severity

Error.

## Trigger

A `[Policy]` class has type parameters, or is nested in a type that has them.

A policy is resolved by its name, and `[RequirePolicy]` carries only that name
and constant arguments. Nothing can choose a type argument, so the generator
cannot register or call the class.

## Triggering code

```csharp
[Policy("tenant")]
public sealed class TenantPolicy<T> : IAuthorizationPolicy   // ZAUTH010
{
    public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(
        ISecurityContext ctx, CancellationToken ct = default)
        => /* ... */;
}
```

## Fix

Keep the generic class as a base without `[Policy]`, and put `[Policy]` on a
closed, non-generic class for each name:

```csharp
public abstract class TenantPolicy<T> : IAuthorizationPolicy
{
    public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(
        ISecurityContext ctx, CancellationToken ct = default)
        => /* ... */;
}

[Policy("tenant")]
public sealed class OrderTenantPolicy : TenantPolicy<Order>;
```

## Requests that name a rejected policy

The `AuthorizerFor<T>` of a request that names a policy the generator rejected,
with this error or with `ZAUTH003`, `ZAUTH004` or `ZAUTH008`, always denies. If
you suppress the error, the request is refused with `policy.deny` rather than
run without the check. That also holds when a valid policy has the same name.

A requirement that names an unknown policy, `ZAUTH001`, or passes arguments that
do not fit, `ZAUTH007`, is treated the same way.
