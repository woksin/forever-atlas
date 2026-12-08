using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Leveling.Preferences;

[Command]
public record SetLevelingPreferences(CharacterId CharacterId, LevelingStyle Style, bool AvoidPvp, bool Solo, LevelingHorizon Horizon)
{
    public LevelingPreferencesSet Handle() => new(Style, AvoidPvp, Solo, Horizon.Value);
}

public class SetLevelingPreferencesValidator : CommandValidator<SetLevelingPreferences>
{
    public SetLevelingPreferencesValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Style).IsInEnum();
        RuleFor(command => command.Horizon == null ? 0 : command.Horizon.Value)
            .InclusiveBetween(1, 10).OverridePropertyName(nameof(SetLevelingPreferences.Horizon)).WithName("Horizon");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("leveling-preferences-set")]
public record LevelingPreferencesSet(LevelingStyle Style, bool AvoidPvp, bool Solo, int Horizon);
