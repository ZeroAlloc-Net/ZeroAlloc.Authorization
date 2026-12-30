---
id: zauth011
title: ZAUTH011
sidebar_position: 11
---

# ZAUTH011 — [RequirePolicy] request type is generic

## Severity

Error. It cannot be suppressed or lowered.

## Trigger

A type with `[RequirePolicy]` or `[RequireAnyPolicy]` has type parameters, or is
nested in a type that has them.

The generator emits and registers one `AuthorizerFor<TRequest>` per request
type, and it cannot name a generic one without its type arguments. A host takes
a missing authorizer to mean that the request needs no policy, so with the error
suppressed the request would run unchecked.

## Triggering code

```csharp
[RequirePolicy("AdminOnly")]
public sealed record Delete<T>(int Id);   // ZAUTH011
```

## Fix

Keep the generic type as a base without the attribute, and put the attribute on
a closed, non-generic type for each request:

```csharp
public abstract record Delete<T>(int Id);

[RequirePolicy("AdminOnly")]
public sealed record DeleteOrder(int Id) : Delete<Order>(Id);
```

The requirement is not inherited, so each derived request needs its own
attribute.
