// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Settings.SetupVault.Removing;
using ForeverAtlas.Settings.SetupVault.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Settings.SetupVault.History;

static class SetupVaultUndo
{
    /// <summary>
    /// Decides the undo of one addon setup change: removing a setup the change first saved, or reinstating the revision
    /// it replaced or removed. It is refused when the vault no longer holds the entry as the change left it, when the
    /// earlier revision cannot be read, or when the vault would no longer fit.
    /// </summary>
    /// <param name="streamId">The stream the change was recorded on.</param>
    /// <param name="workspace">The workspace of the command.</param>
    /// <param name="isDemo">Whether the workspace is the demo workspace, which has no vault to write.</param>
    /// <param name="change">The change to undo.</param>
    /// <param name="vault">Reads the vault as the command leaves it.</param>
    /// <param name="revision">Reads the details an entry had at an earlier revision.</param>
    /// <returns>The compensating event, or the refusal.</returns>
    internal static async Task<(object? Compensation, UndoProblem? Problem)> Decide(
        Guid streamId, WorkspaceId workspace, bool isDemo, AddonSetupHistoryEntry change,
        Func<Task<AddonSetupVault?>> vault, Func<Guid, ulong, Task<AddonSetupDetails?>> revision)
    {
        if (streamId != workspace.Value || isDemo) return (null, UndoProblem.StateChanged);
        var held = await vault();
        var entryId = change.EntryId.Value;
        var current = held?.Find(entryId);
        if (current?.Revision != change.After) return (null, UndoProblem.StateChanged);
        if (change.Before is not { } before)
            return current is null ? (null, UndoProblem.StateChanged)
                : (new AddonSetupRemoved(workspace, current.Id, current.Details.Name, current.Revision), null);
        var prior = await revision(entryId, before);
        if (prior is null || !AddonSetupDetails.Fits((held?.Entries ?? []).Where(entry => entry.Id != entryId).Select(entry => entry.Details).Append(prior)))
            return (null, UndoProblem.StateChanged);
        return (new AddonSetupRestored(workspace, entryId, prior, before, PreviousRevision: current?.Revision), null);
    }
}

[Command, ProtocolOnly]
internal sealed record ReadUndoAddonSetupRevision(WorkspaceId WorkspaceId, Guid EntryId, ulong Revision)
{
    [Unprotected("The exact revision was already recorded and cannot change. The protected vault read guards current state.")]
    public async Task<UndoAddonSetupRevision> Handle(IEventLog log, IEventTypes types, CancellationToken cancellationToken)
    {
        var filter = new EventSequenceFilter(WorkspaceId, EventTypes: [types.GetEventTypeFor(typeof(AddonSetupSaved)), types.GetEventTypeFor(typeof(AddonSetupRestored))]);
        var sequenceNumber = new EventSequenceNumber(Revision);
        var page = await log.GetPage(new(sequenceNumber, 1, Until: sequenceNumber, Filter: filter), cancellationToken);
        var recorded = page.Events.SingleOrDefault();
        if (recorded is null || recorded.Context.SequenceNumber.Value != Revision) return new(null);
        return new(recorded.Content switch
        {
            AddonSetupSaved saved when saved.WorkspaceId == WorkspaceId && saved.EntryId == EntryId => saved.Details,
            AddonSetupRestored restored when restored.WorkspaceId == WorkspaceId && restored.EntryId == EntryId => restored.Details,
            _ => null
        });
    }
}

// Keep the payload out of the response's string representation as well as the history and public API.
internal sealed class UndoAddonSetupRevision(AddonSetupDetails? details)
{
    internal AddonSetupDetails? Details { get; } = details;
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the vault of the workspace stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoAddonSetupHistory(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<AddonSetupHistory> Handle([LookUpBy(nameof(WorkspaceSource))] AddonSetupHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoAddonSetupVault(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<AddonSetupVault> Handle([LookUpBy(nameof(WorkspaceSource))] AddonSetupVault? vault) => UndoReadProtection.Snapshot(vault);
}
