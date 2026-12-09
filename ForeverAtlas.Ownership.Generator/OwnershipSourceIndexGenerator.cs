using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace ForeverAtlas.Ownership.Generator;

/// <summary>
/// Generates the batch method of the workspace source index reactor from the [EventType] declarations of the compilation,
/// and fails the compilation when an event type declares no valid erasure ownership.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class OwnershipSourceIndexGenerator : IIncrementalGenerator
{
    const string EventTypeAttributeName = "Cratis.Chronicle.Events.EventTypeAttribute";
    const string EventTypeGenerationForAttributeName = "Cratis.Chronicle.Events.EventTypeGenerationForAttribute`1";
    const string OwnedByAttributeName = "ForeverAtlas.Workspaces.Workspace.Erasure.Ownership.OwnedByAttribute";
    const string OwnershipEnumName = "ForeverAtlas.Workspaces.Workspace.Erasure.Ownership.EventOwnership";
    const string ReactorName = "ForeverAtlas.Workspaces.Workspace.Erasure.Ownership.WorkspaceSourceIndex";

    public void Initialize(IncrementalGeneratorInitializationContext context) =>
        context.RegisterSourceOutput(context.CompilationProvider, (output, compilation) => Generate(output, compilation));

    static void Generate(SourceProductionContext output, Compilation compilation)
    {
        var eventType = compilation.GetTypeByMetadataName(EventTypeAttributeName);
        var generationFor = compilation.GetTypeByMetadataName(EventTypeGenerationForAttributeName);
        var ownedBy = compilation.Assembly.GetTypeByMetadataName(OwnedByAttributeName);
        var ownership = compilation.Assembly.GetTypeByMetadataName(OwnershipEnumName);
        var reactor = compilation.Assembly.GetTypeByMetadataName(ReactorName);
        var missing = new[]
        {
            (eventType, EventTypeAttributeName), (ownedBy, OwnedByAttributeName),
            (ownership, OwnershipEnumName), (reactor, ReactorName),
        }.Where(entry => entry.Item1 is null).Select(entry => entry.Item2).ToList();
        if (missing.Count > 0)
        {
            output.ReportDiagnostic(Diagnostic.Create(OwnershipDiagnostics.MissingSymbol, Location.None, "missing " + string.Join(", ", missing)));
            return;
        }

        var defined = new HashSet<object?>(ownership!.GetMembers().OfType<IFieldSymbol>().Where(field => field.HasConstantValue).Select(field => field.ConstantValue));
        var declared = new List<(string Id, INamedTypeSymbol Type)>();
        var failed = false;
        var seenIds = new Dictionary<string, INamedTypeSymbol>(System.StringComparer.Ordinal);

        foreach (var type in AllTypes(compilation.Assembly.GlobalNamespace))
        {
            var attributes = type.GetAttributes();
            var eventAttribute = attributes.FirstOrDefault(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, eventType));
            var ownedAttribute = attributes.FirstOrDefault(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, ownedBy));
            var marker = generationFor is null ? null : attributes.FirstOrDefault(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass?.OriginalDefinition, generationFor));
            var name = type.ToDisplayString();
            var location = type.Locations.FirstOrDefault() ?? Location.None;

            if (marker is not null)
            {
                output.ReportDiagnostic(Diagnostic.Create(OwnershipDiagnostics.UnsupportedEvent, location, name, "historical event generation markers are not supported"));
                failed = true;
                continue;
            }

            if (InheritsEventType(type, eventType!))
            {
                output.ReportDiagnostic(Diagnostic.Create(OwnershipDiagnostics.UnsupportedEvent, location, name, "it derives from another event type, which would broaden event routing"));
                failed = true;
                continue;
            }

            if (eventAttribute is null)
            {
                if (ownedAttribute is not null)
                {
                    output.ReportDiagnostic(Diagnostic.Create(OwnershipDiagnostics.OrphanOwnership, location, name));
                    failed = true;
                }
                continue;
            }

            if (ownedAttribute is null)
            {
                output.ReportDiagnostic(Diagnostic.Create(OwnershipDiagnostics.MissingOwnership, location, name));
                failed = true;
            }
            else if (ownedAttribute.ConstructorArguments.Length != 1 || !defined.Contains(ownedAttribute.ConstructorArguments[0].Value))
            {
                output.ReportDiagnostic(Diagnostic.Create(OwnershipDiagnostics.InvalidOwnership, location, name));
                failed = true;
            }

            var unsupported = Unsupported(compilation, type, eventAttribute, eventType!);
            if (unsupported is not null)
            {
                output.ReportDiagnostic(Diagnostic.Create(OwnershipDiagnostics.UnsupportedEvent, location, name, unsupported));
                failed = true;
                continue;
            }

            var id = eventAttribute.ConstructorArguments.Length > 0 && eventAttribute.ConstructorArguments[0].Value is string explicitId && explicitId.Length > 0
                ? explicitId
                : type.Name;
            if (seenIds.TryGetValue(id, out var first))
            {
                output.ReportDiagnostic(Diagnostic.Create(OwnershipDiagnostics.DuplicateEventId, location, id, first.ToDisplayString(), name));
                failed = true;
                continue;
            }

            seenIds.Add(id, type);
            declared.Add((id, type));
        }

        if (declared.Count == 0 && !failed)
        {
            output.ReportDiagnostic(Diagnostic.Create(OwnershipDiagnostics.MissingSymbol, Location.None, "the compilation declares no event types"));
            return;
        }

        if (failed)
            return;

        output.AddSource("WorkspaceSourceIndex.Index.g.cs", SourceText.From(Render(declared), Encoding.UTF8));
    }

    static string? Unsupported(Compilation compilation, INamedTypeSymbol type, AttributeData eventAttribute, INamedTypeSymbol eventType)
    {
        if (type.IsGenericType || type.ContainingType?.IsGenericType == true) return "generic event types cannot be observed by exact type";
        if (type.TypeKind != TypeKind.Class) return "only classes and records can be events";
        if (!compilation.IsSymbolAccessibleWithin(type, compilation.Assembly)) return "the event type is not accessible to generated code";
        if (eventAttribute.NamedArguments.Length > 0) return "named [EventType] arguments are not supported";
        if (eventAttribute.ConstructorArguments.Length > 0 && eventAttribute.ConstructorArguments[0].Value is not string) return "the [EventType] id must be a string constant";
        var parameters = eventAttribute.AttributeConstructor?.Parameters ?? default;
        for (var index = 1; index < eventAttribute.ConstructorArguments.Length && index < parameters.Length; index++)
            if (!Equals(eventAttribute.ConstructorArguments[index].Value, parameters[index].ExplicitDefaultValue))
                return "an explicit event generation is not supported";
        if (InheritsEventType(type, eventType)) return "it derives from another event type, which would broaden event routing";
        if (type.AllInterfaces.Any(i => i.GetAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, eventType))))
            return "it implements an event interface, which would broaden event routing";
        return null;
    }

    static bool InheritsEventType(INamedTypeSymbol type, INamedTypeSymbol eventType)
    {
        for (var baseType = type.BaseType; baseType is not null; baseType = baseType.BaseType)
            if (baseType.GetAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, eventType)))
                return true;
        return false;
    }

    static IEnumerable<INamedTypeSymbol> AllTypes(INamespaceSymbol ns)
    {
        foreach (var member in ns.GetMembers())
        {
            if (member is INamespaceSymbol child)
            {
                foreach (var nested in AllTypes(child)) yield return nested;
            }
            else if (member is INamedTypeSymbol type)
            {
                foreach (var nested in WithNested(type)) yield return nested;
            }
        }
    }

    static IEnumerable<INamedTypeSymbol> WithNested(INamedTypeSymbol type)
    {
        yield return type;
        foreach (var nested in type.GetTypeMembers().SelectMany(WithNested)) yield return nested;
    }

    static string Render(List<(string Id, INamedTypeSymbol Type)> declared)
    {
        var builder = new StringBuilder();
        builder.AppendLine("// <auto-generated/>");
        builder.AppendLine("#nullable enable");
        builder.AppendLine("namespace ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;");
        builder.AppendLine();
        builder.AppendLine("internal sealed partial class WorkspaceSourceIndex");
        builder.AppendLine("{");
        foreach (var (_, type) in declared.OrderBy(entry => entry.Id, System.StringComparer.Ordinal)
                     .ThenBy(entry => entry.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), System.StringComparer.Ordinal))
            builder.AppendLine("    [global::Cratis.Chronicle.Observation.Observes<" + type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + ">]");
        builder.AppendLine("    public global::System.Threading.Tasks.Task Index(global::Cratis.Chronicle.Observation.EventBatch batch) => _store.Index(batch);");
        builder.AppendLine("}");
        return builder.ToString();
    }
}
