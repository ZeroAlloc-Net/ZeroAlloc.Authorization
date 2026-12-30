using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace ZeroAlloc.Authorization.Generator.Tests;

/// <summary>
/// A [Policy] class the generator rejects gets its own error and nothing else: the generated code
/// still compiles, the policy is not registered, a request that needs it gets no authorizer, and
/// its name is not reported as unknown.
/// </summary>
public sealed class RejectedPolicyTests
{
    private const string Prelude = """
        using System.Threading;
        using System.Threading.Tasks;
        using ZeroAlloc.Authorization;
        using ZeroAlloc.Results;
        namespace MyApp;

        """;

    private const string Evaluate = """
            public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, CancellationToken ct = default)
                => new(UnitResult<AuthorizationFailure>.Success());
        """;

    // One request that needs only the rejected policy, one that needs it in an OR group beside a
    // good one, and one that does not need it.
    private const string Requests = """

        [Policy("admin")]
        public sealed class AdminPolicy : IAuthorizationPolicy
        {
            public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, CancellationToken ct = default)
                => new(UnitResult<AuthorizationFailure>.Success());
        }

        [RequirePolicy("tenant")]
        public sealed record NeedsTenant(int Id);

        [RequireAnyPolicy("admin", "tenant")]
        public sealed record NeedsEither(int Id);

        [RequirePolicy("admin")]
        public sealed record NeedsAdmin(int Id);
        """;

    [Theory]
    // A generic policy.
    [InlineData("""
        [Policy("tenant")]
        public sealed class TenantPolicy<T> : IAuthorizationPolicy
        {
        """ + "\n" + Evaluate + "\n}", "ZAUTH010")]
    // Nested in a generic type, however deep: the policy cannot be named without T either.
    [InlineData("""
        public static class Outer<T>
        {
            public static class Middle
            {
                [Policy("tenant")]
                public sealed class TenantPolicy : IAuthorizationPolicy
                {
        """ + "\n" + Evaluate + "\n}}}", "ZAUTH010")]
    // Abstract and generic: one error, whose fix covers both.
    [InlineData("""
        [Policy("tenant")]
        public abstract class TenantPolicy<T> : IAuthorizationPolicy
        {
        """ + "\n" + Evaluate + "\n}", "ZAUTH010")]
    // The interface's type argument is the class's: no argument can match it, which is not ZAUTH007's to say.
    [InlineData("""
        [Policy("tenant")]
        public sealed class TenantPolicy<T> : IAuthorizationPolicy<T>
        {
            public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, T a, CancellationToken ct = default)
                => new(UnitResult<AuthorizationFailure>.Success());
        }
        """, "ZAUTH010")]
    [InlineData("""
        [Policy("tenant")]
        public abstract class TenantPolicy : IAuthorizationPolicy
        {
        """ + "\n" + Evaluate + "\n}", "ZAUTH004")]
    [InlineData("""
        [Policy("tenant")]
        public sealed class TenantPolicy { }
        """, "ZAUTH003")]
    [InlineData("""
        [Policy("tenant")]
        public sealed class TenantPolicy : IAuthorizationPolicy, IAuthorizationPolicy<int>
        {
            public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, int a, CancellationToken ct = default)
                => new(UnitResult<AuthorizationFailure>.Success());
        """ + "\n" + Evaluate + "\n}", "ZAUTH008")]
    public void RejectedPolicy_ReportsItsErrorOnly_AndIsLeftOutOfTheGeneratedCode(string policy, string id)
    {
        var (diagnostics, errors, generated) = Run(Compile(Prelude + policy + Requests));

        Assert.True(errors.Length == 0, string.Join("\n", errors));
        Assert.Equal(id, Assert.Single(diagnostics).Id);
        Assert.DoesNotContain("TenantPolicy", generated, StringComparison.Ordinal);
        // No authorizer rather than one that skips the check.
        Assert.DoesNotContain("NeedsTenant", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("NeedsEither", generated, StringComparison.Ordinal);
        Assert.Contains("class GeneratedAuthorizerFor_MyApp_NeedsAdmin", generated, StringComparison.Ordinal);
        Assert.Contains("AddScoped<global::MyApp.AdminPolicy>", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void ZAUTH010_SaysWhyAndWhatToDo()
    {
        var (diagnostics, _, _) = Run(Compile(Prelude + """
            [Policy("tenant")]
            public sealed class TenantPolicy<T> : IAuthorizationPolicy
            {
            """ + "\n" + Evaluate + "\n}"));

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(
            "[Policy(\"tenant\")] class 'global::MyApp.TenantPolicy<T>' is generic or nested in a generic type. "
                + "A policy is resolved by its name, which cannot pick a type argument; put [Policy] on a closed, "
                + "non-generic class, for example one that derives from this one.",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("IAuthorizationPolicy", "", "[RequirePolicy(\"tenant\")]")]
    [InlineData("IAuthorizationPolicy<T>", "T a, ", "[RequirePolicy(\"tenant\", 1)]")]
    public void ClosedClassDerivedFromAGenericBase_Works(string baseInterface, string parameter, string requirement)
    {
        var (diagnostics, errors, generated) = Run(Compile(Prelude + $$"""
            public abstract class TenantPolicyBase<T> : {{baseInterface}}
            {
                public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, {{parameter}}CancellationToken ct = default)
                    => new(UnitResult<AuthorizationFailure>.Success());
            }

            [Policy("tenant")]
            public sealed class TenantPolicy : TenantPolicyBase<int> { }

            {{requirement}}
            public sealed record NeedsTenant(int Id);
            """));

        Assert.Empty(diagnostics);
        Assert.True(errors.Length == 0, string.Join("\n", errors));
        Assert.Contains("AddScoped<global::MyApp.TenantPolicy>", generated, StringComparison.Ordinal);
        Assert.Contains("class GeneratedAuthorizerFor_MyApp_NeedsTenant", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void GenericPolicyInAReferencedAssembly_IsRejected()
    {
        var library = Compile(Prelude + """
            [Policy("tenant")]
            public sealed class TenantPolicy<T> : IAuthorizationPolicy
            {
            """ + "\n" + Evaluate + "\n}").WithAssemblyName("Library");
        var app = Compile("""
            using ZeroAlloc.Authorization;
            namespace App;

            [RequirePolicy("tenant")]
            public sealed record NeedsTenant(int Id);
            """).AddReferences(library.ToMetadataReference());

        var (diagnostics, errors, generated) = Run(app);

        Assert.True(errors.Length == 0, string.Join("\n", errors));
        Assert.Equal("ZAUTH010", Assert.Single(diagnostics).Id);
        Assert.DoesNotContain("TenantPolicy", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("NeedsTenant", generated, StringComparison.Ordinal);
    }

    private static (ImmutableArray<Diagnostic> Diagnostics, string[] Errors, string Generated) Run(CSharpCompilation compilation)
    {
        CSharpGeneratorDriver.Create(new PolicyRegistryGenerator().AsSourceGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);

        var errors = output.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => d.ToString())
            .ToArray();
        var generated = string.Concat(output.SyntaxTrees.Skip(compilation.SyntaxTrees.Length).Select(t => t.ToString()));
        return (diagnostics, errors, generated);
    }

    private static CSharpCompilation Compile(string source) =>
        CSharpCompilation.Create(
            "TestAssembly",
            [CSharpSyntaxTree.ParseText(source)],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                .Select(path => MetadataReference.CreateFromFile(path)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
}
