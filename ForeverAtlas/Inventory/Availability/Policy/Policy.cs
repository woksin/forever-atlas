using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Inventory.Availability.Listing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Inventory.Availability.Policy;

/// <summary>
/// Sets which non-bag stock the workspace counts as available (ADR 0027): fresh, non-COD mail attachments for
/// the receiving character, and own unsold auction listings as a separate recoverable column.
/// </summary>
[Command]
public record SetAvailabilityPolicy(WorkspaceId WorkspaceId, bool CountMailAttachments, bool CountUnsoldListings) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : AvailabilityPolicyId.For(WorkspaceId);

    public IEnumerable<AvailabilityPolicySet> Handle(WorkspaceAvailabilityPolicy? current)
    {
        var unchanged = current is null
            ? CountMailAttachments == AvailabilityPolicy.Default.CountMailAttachments && CountUnsoldListings == AvailabilityPolicy.Default.CountUnsoldListings
            : current.CountMailAttachments == CountMailAttachments && current.CountUnsoldListings == CountUnsoldListings;
        return unchanged ? [] : [new(WorkspaceId, CountMailAttachments, CountUnsoldListings)];
    }
}

public class SetAvailabilityPolicyValidator : CommandValidator<SetAvailabilityPolicy>
{
    public SetAvailabilityPolicyValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("availability-policy-set")]
public record AvailabilityPolicySet(WorkspaceId WorkspaceId, bool CountMailAttachments, bool CountUnsoldListings);
