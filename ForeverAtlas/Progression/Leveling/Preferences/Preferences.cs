using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Progression.Leveling.Preferences;

[Command]
public record SetLevelingPreferences(CharacterId CharacterId, LevelingStyle Style, bool AvoidPvp, bool Solo, int Horizon)
{
    public LevelingPreferencesSet Handle() => new(Style, AvoidPvp, Solo, Horizon);
}

public class SetLevelingPreferencesValidator : CommandValidator<SetLevelingPreferences>
{
    public SetLevelingPreferencesValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Style).IsInEnum();
        RuleFor(command => command.Horizon).InclusiveBetween(1, 10);
    }
}

[EventType("leveling-preferences-set")]
public record LevelingPreferencesSet(LevelingStyle Style, bool AvoidPvp, bool Solo, int Horizon);
