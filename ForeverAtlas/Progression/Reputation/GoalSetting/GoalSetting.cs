using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;

namespace ForeverAtlas.Progression.Reputation.GoalSetting;

[Command]
public record SetReputationGoal(CharacterId CharacterId, FactionKey Faction, ReputationStanding Target)
{
    public ReputationGoalSet Handle() => new(Faction, Target);
}

public class SetReputationGoalValidator : CommandValidator<SetReputationGoal>
{
    public SetReputationGoalValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor<FactionKey>(command => command.Faction).NotNull().Must(faction => faction is null || faction.Value > 0).WithMessage("A faction id is a positive number.");
        RuleFor(command => command.Target).IsInEnum().NotEqual(ReputationStanding.Unknown);
    }
}

[EventType("reputation-goal-set")]
public record ReputationGoalSet(FactionKey Faction, ReputationStanding Target);
