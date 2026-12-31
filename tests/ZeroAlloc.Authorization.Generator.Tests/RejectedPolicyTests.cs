using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using ZeroAlloc.Results;

namespace ZeroAlloc.Authorization.Generator.Tests;

/// <summary>
/// A [Policy] class the generator rejects gets its own error and nothing else: the generated code
/// still compiles, the policy is not registered, the authorizer of a request that needs it denies,
/// and its name is not reported as unknown. A request whose own requirement is wrong is denied the
/// same way, and one that can have no authorizer is an error that cannot be suppressed.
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
    public async Task RejectedPolicy_ReportsItsErrorOnly_AndItsRequestsAreDenied(string policy, string id)
    {
        var (diagnostics, errors, generated, assembly) = Run(Compile(Prelude + policy + Requests));

        Assert.True(errors.Length == 0, string.Join("\n", errors));
        Assert.Equal(id, Assert.Single(diagnostics).Id);
        Assert.DoesNotContain("TenantPolicy", generated, StringComparison.Ordinal);
        // An authorizer that denies, not a missing one: a host takes no authorizer to mean that the
        // request needs no policy, so it would run unchecked if the error is suppressed.
        foreach (var request in new[] { "NeedsTenant", "NeedsEither" })
        {
            Assert.Contains($"AuthorizerFor<global::MyApp.{request}>, ", generated, StringComparison.Ordinal);
            var result = await EvaluateAuthorizer(assembly!, "GeneratedAuthorizerFor_MyApp_" + request);
            Assert.True(result.IsFailure);
            Assert.Equal(AuthorizationFailure.DefaultDenyCode, result.Error.Code);
            Assert.Contains("'tenant'", result.Error.Reason, StringComparison.Ordinal);
        }
        Assert.Contains("class GeneratedAuthorizerFor_MyApp_NeedsAdmin", generated, StringComparison.Ordinal);
        Assert.Contains("AddScoped<global::MyApp.AdminPolicy>", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void ZAUTH010_SaysWhyAndWhatToDo()
    {
        var (diagnostics, _, _, _) = Run(Compile(Prelude + """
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
        var (diagnostics, errors, generated, _) = Run(Compile(Prelude + $$"""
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

        var (diagnostics, errors, generated, _) = Run(app);

        Assert.True(errors.Length == 0, string.Join("\n", errors));
        Assert.Equal("ZAUTH010", Assert.Single(diagnostics).Id);
        Assert.DoesNotContain("TenantPolicy", generated, StringComparison.Ordinal);
        Assert.Contains("\"Policy 'tenant' was rejected", generated, StringComparison.Ordinal);
    }

    // The rejected policy decides, whichever is declared first: the valid one is not the policy the
    // request may have meant. Two of one name is ZAUTH002 as well.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RejectedPolicy_SharingItsNameWithAValidOne_StillDenies(bool rejectedFirst)
    {
        const string rejected = """

            [Policy("tenant")]
            public sealed class RejectedTenantPolicy { }

            """;
        const string valid = """

            [Policy("tenant")]
            public sealed class ValidTenantPolicy : IAuthorizationPolicy
            {
            """ + "\n" + Evaluate + "\n}\n";
        var (diagnostics, errors, _, assembly) = Run(Compile(
            Prelude + (rejectedFirst ? rejected + valid : valid + rejected) + """
            [RequirePolicy("tenant")]
            public sealed record NeedsTenant(int Id);
            """));

        Assert.True(errors.Length == 0, string.Join("\n", errors));
        Assert.Equal(["ZAUTH002", "ZAUTH003"], diagnostics.Select(d => d.Id).Order(StringComparer.Ordinal));
        var result = await EvaluateAuthorizer(assembly!, "GeneratedAuthorizerFor_MyApp_NeedsTenant");
        Assert.True(result.IsFailure);
        Assert.Equal(AuthorizationFailure.DefaultDenyCode, result.Error.Code);
    }

    // A rejected policy registers nothing, so on its own it must not bring in a registration that a
    // project without the DI abstractions cannot compile.
    [Theory]
    [InlineData("public sealed class TenantPolicy { }", "ZAUTH003")]
    [InlineData("public abstract class TenantPolicy : IAuthorizationPolicy\n{\n" + Evaluate + "\n}", "ZAUTH004")]
    [InlineData("public sealed class TenantPolicy<T> : IAuthorizationPolicy\n{\n" + Evaluate + "\n}", "ZAUTH010")]
    public void OnlyARejectedPolicy_WithoutDependencyInjection_EmitsNothing(string policy, string id)
    {
        var compilation = Compile(Prelude + "[Policy(\"tenant\")]\n" + policy);
        compilation = compilation.RemoveReferences(compilation.References.Where(
            r => Path.GetFileName(r.Display!).StartsWith("Microsoft.Extensions.DependencyInjection", StringComparison.Ordinal)));

        var (diagnostics, errors, generated, _) = Run(compilation);

        Assert.Equal(id, Assert.Single(diagnostics).Id);
        Assert.True(errors.Length == 0, string.Join("\n", errors));
        Assert.Empty(generated);
    }

    // A requirement the generator cannot check must not be skipped: with its error suppressed the
    // request would run without it. "admin" passes, so only the wrong requirement can deny. The
    // policy with an empty name passes too: a blank requirement must not resolve to it.
    [Theory]
    [InlineData("[RequirePolicy(\"unknown\")]", "ZAUTH001", "'unknown'")]
    [InlineData("[RequirePolicy(\"admin\")] [RequirePolicy(\"unknown\")]", "ZAUTH001", "'unknown'")]
    [InlineData("[RequireAnyPolicy(\"unknown\", \"missing\")]", "ZAUTH001", "'unknown'")]
    [InlineData("[RequireAnyPolicy(\"admin\", \"unknown\")]", "ZAUTH001", "'unknown'")]
    [InlineData("[RequirePolicy(\"\")]", "ZAUTH001", "''")]
    [InlineData("[RequirePolicy(null!)]", "ZAUTH001", "''")]
    [InlineData("[RequirePolicy(\"admin\")] [RequirePolicy(\"\")]", "ZAUTH001", "''")]
    [InlineData("[RequireAnyPolicy]", "ZAUTH001", "''")]
    [InlineData("[RequireAnyPolicy(null!)]", "ZAUTH001", "''")]
    [InlineData("[RequirePolicy(\"admin\")] [RequireAnyPolicy(null!)]", "ZAUTH001", "''")]
    [InlineData("[RequireAnyPolicy(\"\", \"\")]", "ZAUTH001", "''")]
    [InlineData("[RequireAnyPolicy(\"admin\", null!)]", "ZAUTH001", "''")]
    [InlineData("[RequirePolicy(\"admin\", 1)]", "ZAUTH007", "'admin'")]
    [InlineData("[RequirePolicy(\"age\")]", "ZAUTH007", "'age'")]
    [InlineData("[RequirePolicy(\"admin\")] [RequirePolicy(\"age\", \"18\")]", "ZAUTH007", "'age'")]
    [InlineData("[RequireAnyPolicy(\"admin\", \"age\")]", "ZAUTH007", "'age'")]
    public async Task RequirementThatCannotBeChecked_IsDenied(string requirement, string id, string named)
    {
        var (diagnostics, errors, generated, assembly) = Run(Compile(Prelude + """
            [Policy("age")]
            public sealed class AgePolicy : IAuthorizationPolicy<int>
            {
                public ValueTask<UnitResult<AuthorizationFailure>> EvaluateAsync(ISecurityContext ctx, int a, CancellationToken ct = default)
                    => new(UnitResult<AuthorizationFailure>.Success());
            }

            [Policy("")]
            public sealed class NamelessPolicy : IAuthorizationPolicy
            {
            """ + "\n" + Evaluate + "\n}\n" + Requests.Replace("\"tenant\"", "\"admin\"", StringComparison.Ordinal) + "\n" + requirement + "\npublic sealed record Target(int Id);"));

        Assert.True(errors.Length == 0, string.Join("\n", errors));
        Assert.All(diagnostics, d => Assert.Equal(id, d.Id));
        Assert.NotEmpty(diagnostics);
        Assert.Contains("AuthorizerFor<global::MyApp.Target>, ", generated, StringComparison.Ordinal);
        var result = await EvaluateAuthorizer(assembly!, "GeneratedAuthorizerFor_MyApp_Target");
        Assert.True(result.IsFailure);
        Assert.Equal(AuthorizationFailure.DefaultDenyCode, result.Error.Code);
        Assert.Contains(named, result.Error.Reason, StringComparison.Ordinal);
    }

    // The compiler reports the argument; an unknown policy '' on top would only distract.
    [Theory]
    [InlineData("[RequirePolicy(Missing)]")]
    [InlineData("[RequireAnyPolicy(\"admin\", Missing)]")]
    [InlineData("[RequireAnyPolicy(Missing)]")]
    public void ArgumentThatDoesNotCompile_IsLeftToTheCompiler(string requirement)
    {
        var (diagnostics, errors, _, _) = Run(Compile(
            Prelude + Requests.Replace("\"tenant\"", "\"admin\"", StringComparison.Ordinal) + "\n" + requirement + "\npublic sealed record Target(int Id);"));

        Assert.Empty(diagnostics);
        Assert.Contains(errors, e => e.ToString().Contains("CS0103", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("[RequirePolicy(\"admin\")] public sealed record Cmd<T>(T Id);")]
    [InlineData("[RequireAnyPolicy(\"admin\", \"admin\")] public sealed record Cmd<T>(T Id);")]
    [InlineData("public static class Outer<T> { public static class Middle { [RequirePolicy(\"admin\")] public sealed record Cmd(int Id); } }")]
    public void GenericRequest_ReportsZAUTH011Only(string request)
    {
        var (diagnostics, errors, generated, _) = Run(Compile(Prelude + Requests.Replace("\"tenant\"", "\"admin\"", StringComparison.Ordinal) + "\n" + request));

        Assert.True(errors.Length == 0, string.Join("\n", errors));
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("ZAUTH011", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.DoesNotContain("Cmd", generated, StringComparison.Ordinal);
        Assert.Contains("class GeneratedAuthorizerFor_MyApp_NeedsAdmin", generated, StringComparison.Ordinal);
    }

    // A generic request gets no authorizer, which a host takes to mean that it needs no policy. So
    // the error has to stop the build however it is configured.
    [Fact]
    public void ZAUTH011_CannotBeSuppressed()
    {
        var compilation = Compile("#pragma warning disable ZAUTH011\n" + Prelude + Requests.Replace("\"tenant\"", "\"admin\"", StringComparison.Ordinal)
            + "\n[RequirePolicy(\"admin\")] public sealed record Cmd<T>(T Id);");
        compilation = compilation.WithOptions(compilation.Options.WithSpecificDiagnosticOptions(
            [new KeyValuePair<string, ReportDiagnostic>("ZAUTH011", ReportDiagnostic.Suppress)]));

        var (diagnostics, _, _, _) = Run(compilation);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("ZAUTH011", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.False(diagnostic.IsSuppressed);
    }

    [Fact]
    public void ClosedRequestDerivedFromAGenericBase_Works()
    {
        var (diagnostics, errors, generated, _) = Run(Compile(Prelude + Requests.Replace("\"tenant\"", "\"admin\"", StringComparison.Ordinal) + """

            public abstract record Cmd<T>(T Id);

            [RequirePolicy("admin")]
            public sealed record IntCmd(int Id) : Cmd<int>(Id);
            """));

        Assert.Empty(diagnostics);
        Assert.True(errors.Length == 0, string.Join("\n", errors));
        Assert.Contains("class GeneratedAuthorizerFor_MyApp_IntCmd", generated, StringComparison.Ordinal);
    }

    // The assembly is null when the compilation does not compile.
    private static (ImmutableArray<Diagnostic> Diagnostics, string[] Errors, string Generated, Assembly? Assembly) Run(CSharpCompilation compilation)
    {
        CSharpGeneratorDriver.Create(new PolicyRegistryGenerator().AsSourceGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);

        var errors = output.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => d.ToString())
            .ToArray();
        var generated = string.Concat(output.SyntaxTrees.Skip(compilation.SyntaxTrees.Length).Select(t => t.ToString()));
        using var image = new MemoryStream();
        var assembly = output.Emit(image).Success ? Assembly.Load(image.ToArray()) : null;
        return (diagnostics, errors, generated, assembly);
    }

    private static async Task<UnitResult<AuthorizationFailure>> EvaluateAuthorizer(Assembly assembly, string authorizerName)
    {
        var type = assembly.GetType("ZeroAlloc.Authorization.Generated." + authorizerName, throwOnError: true)!;
        // A denying authorizer resolves nothing, so it needs no service provider.
        var authorizer = Activator.CreateInstance(type, [null])!;
        var pending = type.GetMethod("EvaluateAsync")!.Invoke(authorizer, [AnonymousSecurityContext.Instance, CancellationToken.None]);
        return await (ValueTask<UnitResult<AuthorizationFailure>>)pending!;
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
