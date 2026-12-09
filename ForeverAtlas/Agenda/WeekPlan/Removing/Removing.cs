using Cratis.Monads;
using ForeverAtlas.Agenda.WeekPlan.Listing;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.WeekPlan.Removing;

[Command]
public record RemoveWeekBlock(WeekBlockId WeekBlockId)
{
    public Result<WeekBlockRemoved, ValidationResult> Handle(WeekBlock? block) =>
        block is null
            ? ValidationResult.Error("Only a placed block can be removed.", [nameof(WeekBlockId)])
            : new WeekBlockRemoved();
}

/// <summary>
/// The player took a planned block off their week. It says nothing about whether the activity was done.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("week-block-removed")]
public record WeekBlockRemoved;
