using Cratis.Chronicle.Events;
using Cratis.Chronicle.Keys;
using Cratis.Chronicle.Projections;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Onboarding.Setup.Mapping;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Roster.Directory;

/// <summary>The workspace of a present directory entry, whether active or retired.</summary>
[ReadModel]
public record CharacterDirectoryMembership([Key] CharacterId Id, WorkspaceId? WorkspaceId, EventSequenceNumber? FirstObservation);

public class CharacterDirectoryMembershipProjection : IProjectionFor<CharacterDirectoryMembership>
{
    public void Define(IProjectionBuilderFor<CharacterDirectoryMembership> builder) => builder
        .Passive()
        .NoAutoMap()
        .From<CharacterObserved>(from => from
            .SetOnce(model => model.WorkspaceId).To(observed => observed.WorkspaceId)
            .SetOnce(model => model.FirstObservation).ToEventContextProperty(context => context.SequenceNumber.Value))
        // These facts do not change membership, but were part of the directory entry's conflict set.
        .From<CharacterArchived>()
        .From<CharacterRestored>()
        .From<CharacterIdentityAbsorbed>()
        .From<CharacterIdentityReleased>()
        .From<CharacterContextSet>()
        .From<InventorySectionObserved>()
        .From<CurrencyObserved>()
        .RemovedWith<WorkspaceItemRemoved>()
        .RemovedWith<CharacterRemovedWithWorkspace>();
}
