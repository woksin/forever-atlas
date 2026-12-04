using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;

namespace ForeverAtlas.Progression.Reputation.GoalClosing;

[Command]
public record CloseReputationGoal(CharacterId CharacterId, FactionKey Faction)
{
    public ReputationGoalClosed Handle() => new(Faction);
}

public class CloseReputationGoalValidator : CommandValidator<CloseReputationGoal>
{
    public CloseReputationGoalValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Faction).NotNull();
    }
}

[EventType("reputation-goal-closed")]
public record ReputationGoalClosed(FactionKey Faction);
