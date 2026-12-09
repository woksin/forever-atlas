// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// Frozen legacy oracle (D5, D25): no new members.

using Cratis.Chronicle.Events;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Settings.SetupVault.Removing;
using ForeverAtlas.Settings.SetupVault.Saving;

namespace ForeverAtlas.Workspaces.Changes.Journal;

// Revisions point to the original vault events. The journal never stores the string or other entry details.
public sealed record AddonSetupChange(Guid EntryId, ulong? Before, ulong? After);

internal partial record StreamChanges
{
    internal static StreamChanges Reduce(AddonSetupSaved saved, StreamChanges? current, EventContext context) =>
        AddonSetupJournal(current, context, saved.WorkspaceId, saved.Details.Name, RecentChangeKind.AddonSetupSaved,
            new(saved.EntryId, saved.PreviousRevision, context.SequenceNumber.Value));

    internal static StreamChanges Reduce(AddonSetupRemoved removed, StreamChanges? current, EventContext context) =>
        AddonSetupJournal(current, context, removed.WorkspaceId, removed.Name, RecentChangeKind.AddonSetupRemoved,
            new(removed.EntryId, removed.PreviousRevision, null));

    internal static StreamChanges? Reduce(AddonSetupRestored restored, StreamChanges? current, EventContext context) =>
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
