using Cratis.Monads;
using ForeverAtlas.Agenda.WeekPlan.Listing;

namespace ForeverAtlas.Agenda.WeekPlan.Moving;

[Command]
public record MoveWeekBlock(WeekBlockId WeekBlockId, string Day, int StartMinute, int Minutes)
{
    public Result<WeekBlockMoved, ValidationResult> Handle(WeekBlock? block) =>
        block is null
            ? ValidationResult.Error("Only a placed block can be moved.", [nameof(WeekBlockId)])
            : new WeekBlockMoved(Day, StartMinute, Minutes);
}

public class MoveWeekBlockValidator : CommandValidator<MoveWeekBlock>
{
    public MoveWeekBlockValidator()
    {
        RuleFor(command => command.Day).Must(WeekBlockRules.IsDay).WithMessage("Enter the day as yyyy-MM-dd.");
        RuleFor(command => command.StartMinute).InclusiveBetween(0, WeekBlockRules.LastStartMinute);
        RuleFor(command => command.Minutes).InclusiveBetween(WeekBlockRules.MinimumMinutes, WeekBlockRules.MaximumMinutes);
    }
}

/// <summary>The player moved a planned block to another local day, start or length.</summary>
[EventType("week-block-moved")]
public record WeekBlockMoved(string Day, int StartMinute, int Minutes);
