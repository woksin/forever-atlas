using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.Preferences;

namespace ForeverAtlas.Specs.Progression.Leveling.Preferences.for_SetLevelingPreferences;

public class when_setting_the_horizon : Specification
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(10, true)]
    [InlineData(11, false)]
    public async Task should_record_the_numeric_horizon_only_within_the_supported_range(int horizon, bool supported)
    {
        await using var scenario = new CommandScenario<SetLevelingPreferences>();
        var character = CharacterId.New();

        var result = await scenario.Execute(new(character, LevelingStyle.Fastest, false, false, new(horizon)), TestContext.Current.CancellationToken);

        if (supported)
        {
            result.ShouldBeSuccessful();
            await scenario.ShouldHaveAppendedEvent<SetLevelingPreferences, LevelingPreferencesSet>(character, set => set.Horizon == horizon);
        }
        else
        {
            result.ShouldBeRejected();
            result.ValidationResults.Single().Members.ShouldEqual(["horizon"]);
            await scenario.ShouldNotHaveAppendedEvents();
        }
    }
}
