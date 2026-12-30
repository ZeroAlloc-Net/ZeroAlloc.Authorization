using System.Collections.Generic;
using System.Threading;
using Microsoft.CodeAnalysis;
using ZeroAlloc.Authorization.Generator.Diagnostics;

namespace ZeroAlloc.Authorization.Generator.Discovery;

internal static class PolicySymbolWalker
{
    public const string PolicyAttributeFullName        = "ZeroAlloc.Authorization.PolicyAttribute";
    private const string IAuthorizationPolicyFullName  = "ZeroAlloc.Authorization.IAuthorizationPolicy";
    private const string IAuthorizationPolicy1FullName = "ZeroAlloc.Authorization.IAuthorizationPolicy`1";
    private const string IAuthorizationPolicy2FullName = "ZeroAlloc.Authorization.IAuthorizationPolicy`2";
    private const string IAuthorizationPolicy3FullName = "ZeroAlloc.Authorization.IAuthorizationPolicy`3";

    /// <summary>
    /// The policy on one type of this compilation, or null when the type carries no [Policy].
    /// </summary>
    public static PolicyDiscovery? Discover(ISymbol symbol, Compilation compilation)
    {
        if (symbol is not INamedTypeSymbol type) return null;
        var context = WalkContext.Create(compilation);
        return context is null ? null : ProcessType(type, context);
    }

    /// <summary>
    /// The policies declared in the compilation's referenced assemblies, in walk order.
    /// </summary>
    /// <remarks>
    /// Only policies the compilation can use are listed: the generated code names them, and an
    /// internal policy of a referenced assembly would not compile there. The names of the
    /// policies left out go to <paramref name="inaccessibleNames"/>, so the requests that need
    /// them can be left out too.
    /// </remarks>
    public static EquatableArray<PolicyDiscovery> FindInReferences(
        Compilation compilation,
        ISet<string> inaccessibleNames,
        CancellationToken ct)
    {
        var context = WalkContext.Create(compilation);
        if (context is null) return EquatableArray<PolicyDiscovery>.Empty;

        var within = compilation.Assembly;
        var results = new List<PolicyDiscovery>();
        foreach (var refAsm in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            TypeWalker.Walk(refAsm.GlobalNamespace, type =>
            {
                if (ProcessType(type, context) is not { } found) return;
                if (IsUsable(type, within, compilation)) results.Add(found);
                else inaccessibleNames.Add(found.Policy.PolicyName);
            }, ct);
        }
        return new EquatableArray<PolicyDiscovery>(results.ToArray());
    }

    // The policy type and the types of its IAuthorizationPolicy interface are named in the
    // generated code. Other interfaces of the policy are not.
    private static bool IsUsable(INamedTypeSymbol type, IAssemblySymbol within, Compilation compilation)
    {
        if (!TypeAccess.IsAccessible(type, within, compilation)) return false;
        foreach (var i in type.AllInterfaces)
        {
            var def = i.OriginalDefinition;
            if (!string.Equals(def.Name, "IAuthorizationPolicy", System.StringComparison.Ordinal)
                || !string.Equals(def.ContainingNamespace.ToDisplayString(), "ZeroAlloc.Authorization", System.StringComparison.Ordinal))
            {
                continue;
            }
            foreach (var arg in i.TypeArguments)
            {
                if (!TypeAccess.IsAccessible(arg, within, compilation)) return false;
            }
        }
        return true;
    }

    private sealed record WalkContext(
        Compilation Compilation,
        INamedTypeSymbol PolicyAttr,
        INamedTypeSymbol?[] PolicyInterfaces)
    {
        public static WalkContext? Create(Compilation compilation)
        {
            var policyAttr = compilation.GetTypeByMetadataName(PolicyAttributeFullName);
            if (policyAttr is null) return null;

            var policyInterfaces = new INamedTypeSymbol?[4];
            policyInterfaces[0] = compilation.GetTypeByMetadataName(IAuthorizationPolicyFullName);
            policyInterfaces[1] = compilation.GetTypeByMetadataName(IAuthorizationPolicy1FullName);
            policyInterfaces[2] = compilation.GetTypeByMetadataName(IAuthorizationPolicy2FullName);
            policyInterfaces[3] = compilation.GetTypeByMetadataName(IAuthorizationPolicy3FullName);
            return new WalkContext(compilation, policyAttr, policyInterfaces);
        }
    }

    private readonly record struct InterfaceMatch(
        INamedTypeSymbol? Parameterless,
        INamedTypeSymbol? Generic,
        int GenericArity,
        int VariantsCount,
        string VariantsLabel);

    private static InterfaceMatch FindPolicyInterfaces(INamedTypeSymbol type, INamedTypeSymbol?[] policyInterfaces)
    {
        INamedTypeSymbol? implParameterless = null;
        INamedTypeSymbol? implGeneric = null;
        int implGenericArity = 0;
        var implVariantsCount = 0;
        var implVariantsLabel = new System.Text.StringBuilder();

        foreach (var i in type.AllInterfaces)
        {
            var iOrig = i.OriginalDefinition;
            for (int a = 0; a <= 3; a++)
            {
                if (policyInterfaces[a] is null) continue;
                if (SymbolEqualityComparer.Default.Equals(iOrig, policyInterfaces[a]))
                {
                    if (a == 0) implParameterless = i;
                    else { implGeneric = i; implGenericArity = a; }
                    implVariantsCount++;
                    if (implVariantsLabel.Length > 0) implVariantsLabel.Append(", ");
                    implVariantsLabel.Append(a == 0 ? "IAuthorizationPolicy" : $"IAuthorizationPolicy`{a}");
                    break;
                }
            }
        }

        return new InterfaceMatch(implParameterless, implGeneric, implGenericArity, implVariantsCount, implVariantsLabel.ToString());
    }

    private static AttributeData? FindPolicyAttribute(INamedTypeSymbol type, INamedTypeSymbol policyAttr)
    {
        foreach (var a in type.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(a.AttributeClass, policyAttr)) return a;
        }
        return null;
    }

    // ZAUTH003, ZAUTH004, ZAUTH008 and ZAUTH010 are about the class, and are reported at its identifier.
    private static PolicyDiscovery? ProcessType(INamedTypeSymbol type, WalkContext context)
    {
        var policyAttribute = FindPolicyAttribute(type, context.PolicyAttr);
        if (policyAttribute is null) return null;
        if (policyAttribute.ConstructorArguments.Length == 0) return null;
        var nameArg = policyAttribute.ConstructorArguments[0];
        if (nameArg.Value is not string policyName) return null;

        var fqn = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var match = FindPolicyInterfaces(type, context.PolicyInterfaces);
        var typeLocation = SourceLocations.Of(type, context.Compilation);

        if (Rejection(type, match, policyName, fqn, typeLocation) is { } rejection)
        {
            return Rejected(fqn, policyName, policyAttribute, context, rejection);
        }

        var diagnostics = EquatableArray<DiagnosticInfo>.Empty;
        var instantiable = !type.IsAbstract && !type.IsStatic;
        if (!instantiable)
        {
            // ZAUTH004: [Policy] class is abstract/static — DI cannot construct it.
            diagnostics = new EquatableArray<DiagnosticInfo>(new[]
            {
                DiagnosticInfo.Create(Descriptors.PolicyNotInstantiable, typeLocation, fqn),
            });
        }

        var resolved = match.Parameterless ?? match.Generic!;
        var typeArgs = new TypeRef[resolved.TypeArguments.Length];
        for (var i = 0; i < typeArgs.Length; i++)
        {
            typeArgs[i] = TypeRef.From(resolved.TypeArguments[i]);
        }
        var arity = match.Parameterless is not null ? 0 : match.GenericArity;

        var policy = new PolicyInfo(
            fqn,
            policyName,
            arity,
            new EquatableArray<TypeRef>(typeArgs),
            instantiable,
            HasSignature: true,
            SourceLocations.Of(policyAttribute, context.Compilation));
        return new PolicyDiscovery(fqn, policy, diagnostics);
    }

    // Why the type cannot be a policy at all, or null when it can.
    private static DiagnosticInfo? Rejection(
        INamedTypeSymbol type,
        InterfaceMatch match,
        string policyName,
        string fqn,
        LocationInfo? typeLocation)
    {
        // ZAUTH003: [Policy] class must implement IAuthorizationPolicy (any variant).
        if (match.VariantsCount == 0)
        {
            return DiagnosticInfo.Create(Descriptors.PolicyDoesNotImplementInterface, typeLocation, fqn);
        }

        // ZAUTH008: implementing more than one IAuthorizationPolicy variant is ambiguous.
        if (match.VariantsCount > 1)
        {
            return DiagnosticInfo.Create(
                Descriptors.PolicyImplementsMultipleVariants,
                typeLocation,
                policyName,
                fqn,
                match.VariantsLabel);
        }

        // ZAUTH010: the generated code cannot name the class without type arguments, and a policy
        // name cannot pick them.
        return IsGenericOrNestedInGeneric(type)
            ? DiagnosticInfo.Create(Descriptors.PolicyIsGeneric, typeLocation, policyName, fqn)
            : null;
    }

    private static bool IsGenericOrNestedInGeneric(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.Arity > 0) return true;
        }
        return false;
    }

    // A rejected policy keeps its name, so the requests that use it are not reported as naming an
    // unknown policy too. It is never registered, and the authorizers of those requests deny.
    private static PolicyDiscovery Rejected(
        string fqn,
        string policyName,
        AttributeData policyAttribute,
        WalkContext context,
        DiagnosticInfo diagnostic)
    {
        var policy = new PolicyInfo(
            fqn,
            policyName,
            Arity: 0,
            EquatableArray<TypeRef>.Empty,
            IsInstantiable: false,
            HasSignature: false,
            SourceLocations.Of(policyAttribute, context.Compilation));
        return new PolicyDiscovery(fqn, policy, new EquatableArray<DiagnosticInfo>(new[] { diagnostic }));
    }
}
