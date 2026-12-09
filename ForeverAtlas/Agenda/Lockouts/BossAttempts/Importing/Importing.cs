using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.Lockouts.BossAttempts.Importing;

/// <summary>Records the bounded fields the Connector could read from an explicitly mapped own-character file.</summary>
[Command]
public record ImportBossAttemptStats(WorkspaceId WorkspaceId, CharacterId CharacterId, BossAttemptAddon Addon,
    DateTimeOffset FileModifiedAt, [property: NotAudited] BossAttemptRow[] Rows) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is not null ? CharacterId : EventSourceId.Unspecified;

    public Result<BossAttemptSnapshot, ValidationResult> Provide(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace,
        [LookUpBy(nameof(CharacterId))] CharacterDirectoryEntry? character,
        TimeProvider clock)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } ||
            character is not { IsDemo: false, RetiredAt: null } || character.WorkspaceId != WorkspaceId)
            return ValidationResult.Error("Choose an active character in an existing non-demo workspace.", [nameof(CharacterId)]);

        if (FileModifiedAt > clock.GetUtcNow())
            return ValidationResult.Error("Use a valid, non-future SavedVariables file time.", [nameof(FileModifiedAt)]);

        return new BossAttemptSnapshot(BossAttemptLimits.Layout, FileModifiedAt, [.. Rows
            .OrderBy(row => row.Instance, StringComparer.Ordinal)
            .ThenBy(row => row.Boss, StringComparer.Ordinal)
            .ThenBy(row => row.Difficulty, StringComparer.Ordinal)]);
    }

    public IEnumerable<EventForEventSourceId> Handle(BossAttemptSnapshot snapshot, [LookUpBy(nameof(CharacterId))] BossAttemptRecord? current)
    {
        var addon = Addon.Value;
        if (current?.ForAddon(addon) is { } previous && (snapshot.FileModifiedAt < previous.FileModifiedAt ||
            (snapshot.FileModifiedAt == previous.FileModifiedAt && snapshot.Layout == previous.Layout &&
                snapshot.Rows.SequenceEqual(previous.Rows)))) return [];

        return [new(CharacterId, new BossAttemptStatsObserved(WorkspaceId, addon, snapshot))];
    }
}

public class ImportBossAttemptStatsValidator : CommandValidator<ImportBossAttemptStats>
{
    public ImportBossAttemptStatsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.FileModifiedAt).GreaterThan(DateTimeOffset.UnixEpoch)
            .WithMessage("Use a valid, non-future SavedVariables file time.");
        RuleFor(command => command.Rows)
            .Must((command, rows) => command.Addon is { Value: var addon } && BossAttemptLimits.IsBounded(addon, rows))
            .WithMessage("Boss attempt statistics exceed the supported limits or contain invalid entries.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("boss-attempt-stats-observed")]
public record BossAttemptStatsObserved(WorkspaceId WorkspaceId, string Addon, BossAttemptSnapshot Snapshot);
