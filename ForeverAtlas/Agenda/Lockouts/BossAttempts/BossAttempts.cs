using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.BossAttempts.Importing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.Lockouts.BossAttempts;

/// <summary>The most recent recognized per-character file from each addon, not a log of individual fights.</summary>
[ReadModel]
public record BossAttemptRecord(CharacterId Id, WorkspaceId WorkspaceId, BossAttemptSnapshot? Dbm, BossAttemptSnapshot? BigWigs)
{
    public static ISubject<IEnumerable<BossAttemptRecord>> BossAttemptsForCharacter(
        WorkspaceId workspaceId, CharacterId characterId, IReadModels models) =>
        models.Observe<BossAttemptRecord>(row => row.WorkspaceId == workspaceId && row.Id == characterId);

    public static async Task<BossAttemptRecord?> BossAttemptsByCharacterInWorkspace(CharacterId id, WorkspaceId workspaceId, IReadModels models) =>
        await models.GetInstanceById<BossAttemptRecord>(id.Value) is { } record && record.WorkspaceId == workspaceId ? record : null;

    public static BossAttemptRecord? Reduce(WorkspaceItemRemoved _, BossAttemptRecord? current) => null;
    public static BossAttemptRecord? Reduce(CharacterRemovedWithWorkspace _, BossAttemptRecord? current) => null;

    public static BossAttemptRecord Reduce(BossAttemptStatsObserved observed, BossAttemptRecord? current, EventContext context)
    {
        var record = current ?? new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, null, null);
        if (record.WorkspaceId != observed.WorkspaceId || record.ForAddon(observed.Addon) is { } previous &&
            observed.Snapshot.FileModifiedAt < previous.FileModifiedAt) return record;

        return observed.Addon switch
        {
            BossAttemptLimits.Dbm => record with { Dbm = observed.Snapshot },
            BossAttemptLimits.BigWigs => record with { BigWigs = observed.Snapshot },
            _ => record
        };
    }

    internal BossAttemptSnapshot? ForAddon(string addon) => addon == BossAttemptLimits.Dbm ? Dbm : BigWigs;
}

public sealed record BossAttemptSnapshot(string Layout, DateTimeOffset FileModifiedAt, BossAttemptRow[] Rows);
