using ZeroAlloc.Authorization.Generator.Diagnostics;

namespace ZeroAlloc.Authorization.Generator.Discovery;

/// <summary>
/// What the generator found on one [Policy] type: the policy and the diagnostics about it.
/// </summary>
internal sealed record PolicyDiscovery(
    string FullyQualifiedTypeName,
    PolicyInfo Policy,
    EquatableArray<DiagnosticInfo> Diagnostics);
