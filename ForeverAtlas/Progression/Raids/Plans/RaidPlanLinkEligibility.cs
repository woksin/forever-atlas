using Cratis.Chronicle.Events;
using Cratis.Chronicle.Keys;
using Cratis.Chronicle.Projections;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Raids.Cancellation;
using ForeverAtlas.Progression.Raids.Planning;
using ForeverAtlas.Progression.Raids.PrepAcknowledgement;
using ForeverAtlas.Progression.Raids.Rescheduling;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Raids.Plans;

/// <summary>The current raid plan's ownership and roster on its own event source.</summary>
[ReadModel]
public record RaidPlanLinkEligibility([Key] RaidPlanId Id, WorkspaceId? WorkspaceId, EventSequenceNumber? Created,
    EventSequenceNumber? Cancelled, IEnumerable<CharacterId> Characters)
{
    internal bool Allows(WorkspaceId workspace, CharacterId character) =>
        WorkspaceId == workspace && Created is { } created && (Cancelled is not { } cancelled || cancelled.Value <= created.Value) &&
        (!Characters.Any() || Characters.Contains(character));
}

public class RaidPlanLinkEligibilityProjection : IProjectionFor<RaidPlanLinkEligibility>
{
    public void Define(IProjectionBuilderFor<RaidPlanLinkEligibility> builder) => builder
        .Passive()
        .NoAutoMap()
        .From<RaidPlanCreated>(from => from
            .SetOnce(model => model.Created).ToEventContextProperty(context => context.SequenceNumber.Value)
            .SetOnce(model => model.WorkspaceId).To(created => created.WorkspaceId)
            .SetOnce(model => model.Characters).To(created => created.Characters))
        .From<RaidPlanCancelled>(from => from.Set(model => model.Cancelled).ToEventContextProperty(context => context.SequenceNumber.Value))
        // These facts don't change eligibility, but retain the raid plan decision's existing conflict boundary.
        .From<RaidPlanRescheduled>()
        .From<PrepChecklistItemAcknowledged>()
        .RemovedWith<WorkspaceItemRemoved>()
        .RemovedWith<RaidPlanRemovedWithWorkspace>();
}
