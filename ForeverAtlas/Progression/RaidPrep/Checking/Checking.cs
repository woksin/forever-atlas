using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.RaidPrep.Checking;

[Command]
public record SetRaidPrepManualItem(WorkspaceId WorkspaceId, RaidPrepAssignmentId AssignmentId, int ItemIndex, bool IsChecked) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<RaidPrepManualItemChanged, ValidationResult> Handle(RaidPrepBook? book)
    {
        var assignment = book?.Assignments.FirstOrDefault(candidate => candidate.Id == AssignmentId);
        if (book is not { IsDeleted: false } || assignment is null || ItemIndex >= assignment.ManualItems.Length)
        {
            return ValidationResult.Error("Choose a manual check in this workspace's assignment.", [nameof(ItemIndex)]);
        }
        return new RaidPrepManualItemChanged(AssignmentId, ItemIndex, IsChecked);
    }
}

public class SetRaidPrepManualItemValidator : CommandValidator<SetRaidPrepManualItem>
{
    public SetRaidPrepManualItemValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor<RaidPrepAssignmentId>(command => command.AssignmentId).NotNull().Must(id => id is { Value: var value } && value != Guid.Empty);
        RuleFor(command => command.ItemIndex).GreaterThanOrEqualTo(0)
            .WithMessage("Choose a manual check in this workspace's assignment.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("raid-prep-manual-item-changed")]
public record RaidPrepManualItemChanged(RaidPrepAssignmentId AssignmentId, int ItemIndex, bool IsChecked);
