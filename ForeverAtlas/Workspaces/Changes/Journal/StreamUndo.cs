using Cratis.Arc.Chronicle.Commands;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders.Undoing;
using ForeverAtlas.Agenda.WeekPlan.Listing;
using ForeverAtlas.Agenda.WeekPlan.Moving;
using ForeverAtlas.Agenda.WeekPlan.Removing;
using ForeverAtlas.Agenda.WeekPlan.Restoring;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Inventory.MailRouting.Removing;
using ForeverAtlas.Inventory.MailRouting.Restoring;
using ForeverAtlas.Inventory.MailRouting.Updating;
using ForeverAtlas.Inventory.Reservations.Reserve;
using ForeverAtlas.Inventory.Restock.Undoing;
using ForeverAtlas.Market.Selling.Keeping;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workspaces.Changes.Journal;

/// <summary>
/// What an undo reads beyond the change lists: the workspace, single read models by key, and the number of mail
/// routing rules. When several changes are undone together (ADR 0189), <see cref="Apply"/> folds each decided
/// event in, so a later decision in the group sees the characters and the rule count the earlier ones leave.
/// </summary>
internal sealed class UndoReads(WorkspaceId workspaceId, WorkspaceContents workspace, IDecisionReads reads, IReadModels models)
{
    readonly Dictionary<Guid, CharacterDetail?> _characters = [];
    int? _rules;
    int _rulesDelta;

    internal WorkspaceId WorkspaceId { get; } = workspaceId;
    internal WorkspaceContents Workspace { get; } = workspace;

    internal async Task<CharacterDetail?> Character(Guid id)
    {
        if (!_characters.TryGetValue(id, out var character))
            _characters[id] = character = (await reads.Get<CharacterDetail>(id)).Instance;
        return character;
    }

    internal async Task<StreamChanges?> Journal(Guid streamId) => (await reads.Get<StreamChanges>(streamId)).Instance;

    // The count is a query over the stored rules, not a guarded decision read (ADR 0202, limits).
    internal async Task<int> Rules() =>
        (_rules ??= (await models.Current<MailRoutingRule>(rule => rule.WorkspaceId == WorkspaceId)).Count) + _rulesDelta;

    /// <summary>
    /// Folds an event the undo will append into what later decisions read: character events with the reducers of
    /// <see cref="CharacterDetail"/>, and a removed or restored mail routing rule into the rule count.
    /// </summary>
    /// <param name="streamId">The stream the event goes to.</param>
    /// <param name="appended">The event.</param>
    /// <returns>Awaitable task.</returns>
    internal async Task Apply(Guid streamId, object appended)
    {
        switch (appended)
        {
            case MailRoutingRuleRemoved: _rulesDelta--; break;
            case MailRoutingRuleRestored: _rulesDelta++; break;
            case CharacterRestored restored: _characters[streamId] = CharacterDetail.Reduce(restored, await Character(streamId)); break;
            case CharacterIdentityReleased released: _characters[streamId] = CharacterDetail.Reduce(released, await Character(streamId)); break;
            case CharacterRolesSet set: _characters[streamId] = CharacterDetail.Reduce(set, await Character(streamId)); break;
        }
    }
}

/// <summary>
/// Decides the undo of one change recorded on a stream of its own (ADR 0202): the single event that writes the
/// earlier authored state back to that stream, or the reason it is refused. It follows the rule of ADR 0179: the
/// earlier state is put back exactly or nothing is written.
/// </summary>
internal static class StreamUndo
{
    internal static async Task<(object? Compensation, string? Problem)> Decide(StreamChanges journal, StreamChange change, UndoReads reads, DateTimeOffset now)
    {
        if (Unavailable(journal.AvailabilityOf(change, now)) is { } unavailable) return (null, unavailable);

        var prior = change.Prior;
        var current = journal.State;
        return change.Kind switch
        {
            RecentChangeKind.ReminderCreated when current.Reminder is not null => (new ReminderCreationUndone(), null),
            RecentChangeKind.ReminderSnoozed or RecentChangeKind.ReminderCompleted or RecentChangeKind.ReminderAdvanced
                when prior.Reminder is { CompletedAt: null } before && current.Reminder is not null =>
                (new ReminderChangeUndone(before.DueAt, before.SnoozedUntil), null),

            RecentChangeKind.WeekBlockPlaced when current.Block is not null => (new WeekBlockRemoved(), null),
            RecentChangeKind.WeekBlockMoved when prior.Block is { } before && current.Block is not null =>
                (new WeekBlockMoved(before.Day, before.StartMinute, before.Minutes), null),
            RecentChangeKind.WeekBlockRemoved when prior.Block is { } before && current.Block is null => RestoreBlock(before, reads),

            RecentChangeKind.MailRuleDefined when current.Rule is not null => (new MailRoutingRuleRemoved(), null),
            RecentChangeKind.MailRuleUpdated when prior.Rule is { } before && current.Rule is not null =>
                (new MailRoutingRuleUpdated(before.Name, before.Match, before.ItemIds, before.PlanId, before.DestinationId, before.KeepOnSource, before.Priority), null),
            RecentChangeKind.MailRuleRemoved when prior.Rule is { } before && current.Rule is null => await RestoreRule(before, reads),

            // A reserve that was never set is the same as a cleared one: no quantity and no earmark.
            RecentChangeKind.ItemReserveSet when current.Reserve is { } reserve =>
                (new ItemReserveSet(reads.WorkspaceId, reserve.ItemId, prior.Reserve?.Quantity ?? 0, prior.Reserve?.Earmark ?? string.Empty), null),

            RecentChangeKind.RestockProfileSaved when current.Restock is { } profile => await UndoRestock(prior, profile.CharacterId, reads),

            RecentChangeKind.CharacterRolesSet => await UndoRoles(journal, prior.Roles ?? [], reads),
            RecentChangeKind.CharacterArchived => await UndoArchive(journal, reads),

            RecentChangeKind.SellKeepAdded or RecentChangeKind.SellKeepRemoved when change.ItemId is { } itemId =>
                (new SellKeepItemChanged(itemId, change.Kind == RecentChangeKind.SellKeepRemoved), null),

            _ => (null, "That change cannot be undone.")
        };
    }

    static string? Unavailable(UndoAvailability availability) => availability switch
    {
        UndoAvailability.Available => null,
        UndoAvailability.Undone => "That change was already undone.",
        UndoAvailability.Superseded => "A later change was made to what this change involves. Undo the later change first.",
        UndoAvailability.NotSupported => "This kind of change cannot be undone here. Make the change by hand instead.",
        UndoAvailability.Expired => $"Only changes from the last {RecentChanges.UndoWindow.Days} days can be undone.",
        _ => "What this change involves is no longer where the change left it."
    };

    // As when placing: a block for a character outside the roster could not be exported and imported again.
    static (object? Compensation, string? Problem) RestoreBlock(WeekBlock before, UndoReads reads) =>
        before.CharacterId is { } owner && !reads.Workspace.CharacterIds.Contains(owner.Value)
            ? (null, "The character this block was planned for is no longer in this workspace. Place the block again instead.")
            : (new WeekBlockRestored(before.WorkspaceId, before.CharacterId, before.Kind, before.Title, before.Day, before.StartMinute, before.Minutes,
                before.Source, before.SourceId, before.PlacedAt), null);

    static async Task<(object? Compensation, string? Problem)> RestoreRule(MailRoutingRule before, UndoReads reads)
    {
        if (await reads.Rules() >= MailRoutingLimits.MaxRulesPerWorkspace)
            return (null, $"A workspace holds at most {MailRoutingLimits.MaxRulesPerWorkspace} routing rules. Remove one first.");

        return (new MailRoutingRuleRestored(before.WorkspaceId, before.Name, before.Match, before.ItemIds, before.PlanId, before.DestinationId,
            before.KeepOnSource, before.Priority, before.DefinedAt), null);
    }

    static async Task<(object? Compensation, string? Problem)> UndoRestock(AuthoredState prior, CharacterId characterId, UndoReads reads)
    {
        if (!reads.Workspace.CharacterIds.Contains(characterId.Value) || await reads.Character(characterId.Value) is null)
            return (null, "The character of this restock profile is no longer in this workspace.");

        return (new RestockProfileSaveUndone(reads.WorkspaceId, characterId, prior.Restock?.Items ?? [], prior.Restock?.SavedAt), null);
    }

    // As when setting roles: only an active character of the workspace has roles to set.
    static async Task<(object? Compensation, string? Problem)> UndoRoles(StreamChanges journal, CharacterRole[] before, UndoReads reads)
    {
        var character = await reads.Character(journal.Id.Value);
        if (character is not { RetiredAt: null } || character.WorkspaceId != reads.WorkspaceId)
            return (null, "That character is archived or linked to another. Restore it first.");
        if (!(character.Roles ?? []).SequenceEqual(journal.State.Roles ?? []))
            return (null, "The roles of that character are no longer as this change left them.");

        return (new CharacterRolesSet(before), null);
    }

    static async Task<(object? Compensation, string? Problem)> UndoArchive(StreamChanges journal, UndoReads reads)
    {
        var character = await reads.Character(journal.Id.Value);
        if (character is null || character.WorkspaceId != reads.WorkspaceId) return (null, "That character is no longer in this workspace.");
        if (character.ArchivedAt is null) return (null, "That character is not archived.");

        return (new CharacterRestored(reads.WorkspaceId), null);
    }
}
