// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Settings.SetupVault.Saving;

[Command]
[ProtocolOnly]
public record SaveAddonSetup(WorkspaceId WorkspaceId, Guid EntryId, ulong? ExpectedRevision,
    [property: NotAudited] AddonSetupDetails Details) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId;

    public Result<AddonSetupSaved, ValidationResult> Handle(WorkspaceContents? workspace, AddonSetupVault? vault)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || workspace.Id != WorkspaceId || EntryId == Guid.Empty || Details?.IsValid() != true)
            return ValidationResult.Error("Choose an active workspace and enter valid addon setup details.");
        if (vault?.Find(EntryId)?.Revision != ExpectedRevision)
            return ValidationResult.Error("The addon setup changed. Refresh before saving it.");
        if (!AddonSetupDetails.Fits((vault?.Entries ?? []).Where(entry => entry.Id != EntryId).Select(entry => entry.Details).Append(Details)))
            return ValidationResult.Error("This workspace has reached its addon setup vault limit.");
        return new AddonSetupSaved(WorkspaceId, EntryId, Details, ExpectedRevision);
    }
}

[EventType("addon-setup-saved")]
public record AddonSetupSaved(WorkspaceId WorkspaceId, Guid EntryId, AddonSetupDetails Details, ulong? PreviousRevision);
