using Cratis.Arc.Validation;
using ForeverAtlas.Diagnostics.Redaction;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Diagnostics.Bundle.Recording;

public record DiagnosticsBundleSize(long Value) : ConceptAs<long>(Value);

public record RedactionRulesetVersion(string Value) : ConceptAs<string>(Value);

public record DiagnosticsBundleId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<DiagnosticsBundleId>
{
    public static readonly DiagnosticsBundleId NotSet = new(Guid.Empty);

    public static DiagnosticsBundleId New() => new(Guid.NewGuid());

    public static implicit operator DiagnosticsBundleId(Guid value) => new(value);
}

/// <summary>
/// Records that the server created a bundle. Only its size and ruleset version are kept, never its content.
/// </summary>
[Command]
[ProtocolOnly]
public record RecordDiagnosticsBundle(DiagnosticsBundleSize Size, RedactionRulesetVersion RulesetVersion)
{
    public (DiagnosticsBundleId, DiagnosticsBundleCreated) Handle([GeneratedValue] DiagnosticsBundleId id) => (id, new(Size.Value, RulesetVersion.Value));
}

public class RecordDiagnosticsBundleValidator : CommandValidator<RecordDiagnosticsBundle>
{
    public RecordDiagnosticsBundleValidator()
    {
        RuleFor(command => command.Size == null ? 0L : command.Size.Value)
            .InclusiveBetween(1, 10_000_000)
            .OverridePropertyName(nameof(RecordDiagnosticsBundle.Size));
        RuleFor<RedactionRulesetVersion>(command => command.RulesetVersion).Must(version => version?.Value == DiagnosticsRedaction.RulesetVersion);
    }
}

[OwnedBy(EventOwnership.Global)]
[EventType("diagnostics-bundle-created")]
public record DiagnosticsBundleCreated(long Size, string RulesetVersion);
