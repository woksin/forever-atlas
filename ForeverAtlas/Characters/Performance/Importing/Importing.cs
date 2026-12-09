using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Performance.History;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.Performance.Importing;

[Command]
public record ImportCharacterPerformance(WorkspaceId WorkspaceId, CharacterId CharacterId, DateTimeOffset FileModifiedAt,
    [property: NotAudited] PerformanceRow[] Rows) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is not null ? CharacterId : EventSourceId.Unspecified;

    public Result<PerformanceRow[], ValidationResult> Provide(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace,
        [LookUpBy(nameof(CharacterId))] CharacterDirectoryEntry? character,
        TimeProvider clock)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || !WorkspaceContents.OwnsCharacter(workspace, CharacterId) ||
            character is not { IsDemo: false, RetiredAt: null } || character.WorkspaceId != WorkspaceId)
            return ValidationResult.Error("Choose an active character in an existing non-demo workspace.", [nameof(CharacterId)]);

        if (FileModifiedAt > clock.GetUtcNow())
            return ValidationResult.Error("Use a valid, non-future SavedVariables file time.", [nameof(FileModifiedAt)]);

        return Rows;
    }

    public IEnumerable<EventForEventSourceId> Handle(PerformanceRow[] rows, [LookUpBy(nameof(CharacterId))] PerformanceHistory? current)
    {
        if (current is not null && (current.WorkspaceId != WorkspaceId || FileModifiedAt < current.FileModifiedAt)) return [];

        // Append only changed rows that would make it into the retained history.
        var retained = PerformanceHistory.Merge(rows, current);
        var changed = retained.Except(current?.Rows ?? []).ToArray();
        return changed.Length == 0 ? [] : [new(CharacterId, new CharacterPerformanceObserved(WorkspaceId, PerformanceLimits.Layout, FileModifiedAt, changed))];
    }
}

public class ImportCharacterPerformanceValidator : CommandValidator<ImportCharacterPerformance>
{
    public ImportCharacterPerformanceValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.FileModifiedAt).GreaterThan(DateTimeOffset.UnixEpoch)
            .WithMessage("Use a valid, non-future SavedVariables file time.");
        RuleFor(command => command.Rows).Must((command, rows) => rows is { Length: > 0 and <= PerformanceLimits.MaxRows } &&
            rows.All(row => PerformanceLimits.ValidRow(row, command.FileModifiedAt)) &&
            rows.DistinctBy(row => (row.EncounterId, row.EndedAt)).Count() == rows.Length)
            .WithMessage("Performance observations exceed the supported limits or contain invalid entries.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("character-performance-observed")]
public record CharacterPerformanceObserved(WorkspaceId WorkspaceId, string Layout, DateTimeOffset FileModifiedAt, PerformanceRow[] Rows);
