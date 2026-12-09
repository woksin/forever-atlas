using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.StepDeferral;

namespace ForeverAtlas.Specs.Progression.Leveling.StepDeferral.for_DeferLevelingStep;

public class when_deferring_for_a_number_of_hours : Specification
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(1440, true)]
    [InlineData(1441, false)]
    public async Task should_record_the_deadline_only_for_a_supported_duration(int hours, bool supported)
    {
        await using var scenario = new CommandScenario<DeferLevelingStep>();
        var now = new DateTimeOffset(2031, 5, 4, 23, 30, 0, TimeSpan.Zero);
        var character = CharacterId.New();
        scenario.Clock(now);

        var result = await scenario.Execute(new(character, new("step"), new(hours)), TestContext.Current.CancellationToken);

        if (supported)
        {
            result.ShouldBeSuccessful();
            await scenario.ShouldHaveAppendedEvent<DeferLevelingStep, LevelingStepDeferred>(character, deferred => deferred.Until == now.AddHours(hours));
        }
        else
        {
            result.ShouldBeRejected();
            result.ValidationResults.Single().Members.ShouldEqual(["hours"]);
            await scenario.ShouldNotHaveAppendedEvents();
        }
    }
}
