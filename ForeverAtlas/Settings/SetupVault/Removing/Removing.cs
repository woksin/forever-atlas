// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Settings.SetupVault.Removing;

[Command]
[ProtocolOnly]
public record RemoveAddonSetup(WorkspaceId WorkspaceId, AddonSetupEntryId EntryId, ulong ExpectedRevision) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId;

    public Result<AddonSetupRemoved, ValidationResult> Handle(WorkspaceContents? workspace, AddonSetupVault? vault)
    {
        var entryId = EntryId?.Value ?? Guid.Empty;
        return workspace is { IsDeleted: false, IsDemo: false } && workspace.Id == WorkspaceId &&
            vault?.Find(entryId) is { } entry && entry.Revision == ExpectedRevision
                ? new AddonSetupRemoved(WorkspaceId, entryId, entry.Details.Name, entry.Revision)
                : ValidationResult.Error("The addon setup no longer matches. Refresh before removing it.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("addon-setup-removed")]
public record AddonSetupRemoved(WorkspaceId WorkspaceId, Guid EntryId, string Name, ulong PreviousRevision);
