using System.Collections.Immutable;
using ForeverAtlas.Ownership.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Erasure.for_OwnershipSourceIndexGenerator;

/// <summary>Runs the real generator over a small compilation that declares stand-ins for the Chronicle and ownership symbols it binds by metadata name.</summary>
static class OwnershipGeneratorHarness
{
    const string Stubs = """
        namespace Cratis.Chronicle.Events
        {
            [System.AttributeUsage(System.AttributeTargets.Class)]
            public sealed class EventTypeAttribute(string id = "", uint generation = 1) : System.Attribute;
            public abstract class EventTypeGenerationForAttribute(uint generation) : System.Attribute;
            public sealed class EventTypeGenerationForAttribute<T>(uint generation) : EventTypeGenerationForAttribute(generation);
        }
        namespace Cratis.Chronicle.Observation
        {
            public sealed class EventBatch;
            public abstract class ObservesAttribute : System.Attribute;
            [System.AttributeUsage(System.AttributeTargets.Method, AllowMultiple = true)]
            public sealed class ObservesAttribute<T> : ObservesAttribute;
        }
        namespace ForeverAtlas.Workspaces.Workspace.Erasure.Ownership
        {
            using Cratis.Chronicle.Observation;
            public enum EventOwnership { CarriesWorkspace, ViaSource, SharedMarket, Global, AttributableShared, ViaCorrection }
            [System.AttributeUsage(System.AttributeTargets.Class, Inherited = false)]
            public sealed class OwnedByAttribute(EventOwnership ownership) : System.Attribute;
            public sealed class Store { public System.Threading.Tasks.Task Index(EventBatch batch) => System.Threading.Tasks.Task.CompletedTask; }
            internal sealed partial class WorkspaceSourceIndex { readonly Store _store = new(); }
        }
        """;

    const string Header = """
        using Cratis.Chronicle.Events;
        using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;
        """;

    static readonly ImmutableArray<MetadataReference> References =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path)).ToImmutableArray();

    internal sealed record Outcome(ImmutableArray<Diagnostic> Generator, string? Generated, ImmutableArray<Diagnostic> CompilationErrors);

    internal static Outcome Run(string events, bool withReactor = true)
    {
        var stubs = withReactor ? Stubs : Stubs.Replace("internal sealed partial class WorkspaceSourceIndex { readonly Store _store = new(); }", string.Empty);
        var compilation = CSharpCompilation.Create(
            "Fixture",
            [CSharpSyntaxTree.ParseText(stubs), CSharpSyntaxTree.ParseText(Header + "\n" + events)],
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var driver = CSharpGeneratorDriver.Create(new OwnershipSourceIndexGenerator()).RunGeneratorsAndUpdateCompilation(compilation, out var updated, out var diagnostics);
        var generated = driver.GetRunResult().GeneratedTrees.SingleOrDefault()?.ToString();
        return new Outcome(diagnostics, generated, updated.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToImmutableArray());
    }
}
