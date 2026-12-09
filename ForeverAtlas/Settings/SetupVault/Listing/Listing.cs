// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using ForeverAtlas.Settings.SetupVault.Removing;
using ForeverAtlas.Settings.SetupVault.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Settings.SetupVault.Listing;

public sealed record AddonSetupEntry(Guid Id, ulong Revision, AddonSetupDetails Details);

// No Arc query: the only interactive read is the owner-only, no-store vault endpoint.
[ReadModel]
public record AddonSetupVault(WorkspaceId Id, AddonSetupEntry[] Entries)
{
    public static AddonSetupVault Reduce(AddonSetupSaved saved, AddonSetupVault? current, EventContext context) =>
        Put(saved.WorkspaceId, new(saved.EntryId, context.SequenceNumber.Value, saved.Details), current);

    public static AddonSetupVault Reduce(AddonSetupRestored restored, AddonSetupVault? current, EventContext context) =>
        Put(restored.WorkspaceId, new(restored.EntryId, restored.Revision ?? context.SequenceNumber.Value, restored.Details), current);

    public static AddonSetupVault Reduce(AddonSetupRemoved removed, AddonSetupVault? current) =>
        new(removed.WorkspaceId, [.. (current?.Entries ?? []).Where(entry => entry.Id != removed.EntryId)]);

    public static AddonSetupVault? Reduce(WorkspaceDeleted _, AddonSetupVault? current) => null;

    internal AddonSetupEntry? Find(Guid entryId) => Entries.FirstOrDefault(entry => entry.Id == entryId);

    static AddonSetupVault Put(WorkspaceId workspace, AddonSetupEntry entry, AddonSetupVault? current) =>
        new(workspace, [.. (current?.Entries ?? []).Where(existing => existing.Id != entry.Id), entry]);
}

/// <summary>Restore a portable entry, or reinstate an earlier authored revision during undo.</summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("addon-setup-restored")]
public record AddonSetupRestored(WorkspaceId WorkspaceId, Guid EntryId, AddonSetupDetails Details, ulong? Revision = null, ulong? PreviousRevision = null);
