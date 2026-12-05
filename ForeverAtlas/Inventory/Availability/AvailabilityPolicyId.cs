using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.Availability;

public record AvailabilityPolicyId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly AvailabilityPolicyId NotSet = new(Guid.Empty);

    public static AvailabilityPolicyId For(WorkspaceId workspaceId) =>
        new(ObservationIdentifier.For("availability-policy", workspaceId));

    public static implicit operator AvailabilityPolicyId(Guid value) => new(value);
}
