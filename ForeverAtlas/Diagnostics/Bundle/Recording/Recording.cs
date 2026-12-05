using Cratis.Arc.Validation;
using ForeverAtlas.Diagnostics.Redaction;

namespace ForeverAtlas.Diagnostics.Bundle.Recording;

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
public record RecordDiagnosticsBundle(long Size, string RulesetVersion)
{
    public (DiagnosticsBundleId, DiagnosticsBundleCreated) Handle([GeneratedValue] DiagnosticsBundleId id) => (id, new(Size, RulesetVersion));
}

public class RecordDiagnosticsBundleValidator : CommandValidator<RecordDiagnosticsBundle>
{
    public RecordDiagnosticsBundleValidator()
    {
        RuleFor(command => command.Size).InclusiveBetween(1, 10_000_000);
        RuleFor(command => command.RulesetVersion).Must(version => version == DiagnosticsRedaction.RulesetVersion);
    }
}

[EventType("diagnostics-bundle-created")]
public record DiagnosticsBundleCreated(long Size, string RulesetVersion);
