using Microsoft.CodeAnalysis;

namespace ZeroAlloc.Authorization.Generator.Discovery;

internal static class GenericTypes
{
    /// <summary>
    /// Whether the type cannot be named without type arguments, because it or a type around it has
    /// type parameters.
    /// </summary>
    public static bool IsGenericOrNestedInGeneric(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.Arity > 0) return true;
        }
        return false;
    }
}
