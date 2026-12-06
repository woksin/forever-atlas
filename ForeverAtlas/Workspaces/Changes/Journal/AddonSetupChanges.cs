// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Settings.SetupVault;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Settings.SetupVault.Removing;
using ForeverAtlas.Settings.SetupVault.Saving;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Workspaces.Changes.Journal;

// Revisions point to the original vault events. The journal never stores the string or other entry details.
public sealed record AddonSetupChange(Guid EntryId, ulong? Before, ulong? After);

public partial record StreamChanges
{
    public static StreamChanges Reduce(AddonSetupSaved saved, StreamChanges? current, EventContext context) =>
        AddonSetupJournal(current, context, saved.WorkspaceId, saved.Details.Name, RecentChangeKind.AddonSetupSaved,
            new(saved.EntryId, saved.PreviousRevision, context.SequenceNumber.Value));

    public static StreamChanges Reduce(AddonSetupRemoved removed, StreamChanges? current, EventContext context) =>
        AddonSetupJournal(current, context, removed.WorkspaceId, removed.Name, RecentChangeKind.AddonSetupRemoved,
            new(removed.EntryId, removed.PreviousRevision, null));

    public static StreamChanges? Reduce(AddonSetupRestored restored, StreamChanges? current, EventContext context) =>
        restored.Revision is { } revision
            ? AddonSetupJournal(current, context, restored.WorkspaceId, restored.Details.Name, RecentChangeKind.AddonSetupSaved,
                new(restored.EntryId, restored.PreviousRevision, revision))
            : current;

    static StreamChanges AddonSetupJournal(StreamChanges? current, EventContext context, WorkspaceId workspace, string name,
        RecentChangeKind kind, AddonSetupChange change)
    {
        var journal = Start(current, context, workspace);
        return journal.Record(context, kind, $"addon-setup:{change.EntryId:D}", journal.State, name, null, null, addonSetup: change);
    }
}

internal static class AddonSetupUndo
{
    internal static async Task<(object? Compensation, UndoProblem? Problem)> Decide(AddonSetupChange change, UndoReads reads)
    {
        if (reads.Workspace.IsDemo) return (null, UndoProblem.StateChanged);
        var vault = await reads.SetupVault();
        var current = vault?.Find(change.EntryId);
        if (current?.Revision != change.After) return (null, UndoProblem.StateChanged);
        if (change.Before is not { } before)
            return current is null ? (null, UndoProblem.StateChanged)
                : (new AddonSetupRemoved(reads.WorkspaceId, current.Id, current.Details.Name, current.Revision), null);
        var prior = await reads.SetupRevision(change.EntryId, before);
        if (prior is null || !AddonSetupDetails.Fits((vault?.Entries ?? []).Where(entry => entry.Id != change.EntryId).Select(entry => entry.Details).Append(prior)))
            return (null, UndoProblem.StateChanged);
        return (new AddonSetupRestored(reads.WorkspaceId, change.EntryId, prior, before, PreviousRevision: current?.Revision), null);
    }

    internal static async Task<AddonSetupDetails?> Revision(IEventLog log, IEventTypes types, WorkspaceId workspace, Guid entry, ulong revision)
    {
        var filter = new EventSequenceFilter(workspace, EventTypes: [types.GetEventTypeFor(typeof(AddonSetupSaved)), types.GetEventTypeFor(typeof(AddonSetupRestored))]);
        var page = await log.GetPage(EventSequencePageRequest.Forward(new EventSequenceNumber(revision), 1, filter), CancellationToken.None);
        var recorded = page.Events.SingleOrDefault();
        if (recorded is null || recorded.Context.SequenceNumber.Value != revision) return null;
        return recorded.Content switch
        {
            AddonSetupSaved saved when saved.WorkspaceId == workspace && saved.EntryId == entry => saved.Details,
            AddonSetupRestored restored when restored.WorkspaceId == workspace && restored.EntryId == entry => restored.Details,
            _ => null
        };
    }
}
