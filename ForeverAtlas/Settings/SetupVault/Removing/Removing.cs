// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Settings.SetupVault.Removing;

[Command]
[ProtocolOnly]
public record RemoveAddonSetup(WorkspaceId WorkspaceId, Guid EntryId, ulong ExpectedRevision) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId;

    public Result<AddonSetupRemoved, ValidationResult> Handle(WorkspaceContents? workspace, AddonSetupVault? vault) =>
        workspace is { IsDeleted: false, IsDemo: false } && workspace.Id == WorkspaceId &&
        vault?.Find(EntryId) is { } entry && entry.Revision == ExpectedRevision
            ? new AddonSetupRemoved(WorkspaceId, EntryId, entry.Details.Name, entry.Revision)
            : ValidationResult.Error("The addon setup no longer matches. Refresh before removing it.");
}

[EventType("addon-setup-removed")]
public record AddonSetupRemoved(WorkspaceId WorkspaceId, Guid EntryId, string Name, ulong PreviousRevision);
