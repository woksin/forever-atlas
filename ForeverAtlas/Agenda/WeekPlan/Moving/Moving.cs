using Cratis.Monads;
using ForeverAtlas.Agenda.WeekPlan.Listing;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.WeekPlan.Moving;

[Command]
public record MoveWeekBlock(WeekBlockId WeekBlockId, WeekBlockDay Day, WeekBlockStartMinute StartMinute, WeekBlockDurationMinutes Minutes)
{
    public Result<WeekBlockMoved, ValidationResult> Handle(WeekBlock? block) =>
        block is null
            ? ValidationResult.Error("Only a placed block can be moved.", [nameof(WeekBlockId)])
            : new WeekBlockMoved(Day.Value, StartMinute?.Value ?? 0, Minutes.Value);
}

public class MoveWeekBlockValidator : CommandValidator<MoveWeekBlock>
{
    public MoveWeekBlockValidator()
    {
        RuleFor(command => command.Day == null ? null : command.Day.Value)
            .Must(WeekBlockRules.IsDay).WithMessage("Enter the day as yyyy-MM-dd.")
            .OverridePropertyName(nameof(MoveWeekBlock.Day));
        RuleFor(command => command.StartMinute == null ? 0 : command.StartMinute.Value)
            .InclusiveBetween(0, WeekBlockRules.LastStartMinute)
            .OverridePropertyName(nameof(MoveWeekBlock.StartMinute));
        RuleFor(command => command.Minutes == null ? 0 : command.Minutes.Value)
            .InclusiveBetween(WeekBlockRules.MinimumMinutes, WeekBlockRules.MaximumMinutes)
            .OverridePropertyName(nameof(MoveWeekBlock.Minutes));
    }
}

/// <summary>The player moved a planned block to another local day, start or length.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("week-block-moved")]
public record WeekBlockMoved(string Day, int StartMinute, int Minutes);
