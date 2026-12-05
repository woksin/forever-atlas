using ForeverAtlas.Inventory.Availability.Policy;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.Availability.Listing;

/// <summary>
/// The availability policy a workspace chose. A workspace that never chose one has no row and uses <see cref="AvailabilityPolicy.Default" />.
/// </summary>
[ReadModel]
[FromEvent<AvailabilityPolicySet>]
public record WorkspaceAvailabilityPolicy(
    AvailabilityPolicyId Id,
    WorkspaceId WorkspaceId,
    bool CountMailAttachments,
    bool CountUnsoldListings)
{
    public static ISubject<IEnumerable<WorkspaceAvailabilityPolicy>> PolicyInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<WorkspaceAvailabilityPolicy>(policy => policy.WorkspaceId == workspaceId);
}
