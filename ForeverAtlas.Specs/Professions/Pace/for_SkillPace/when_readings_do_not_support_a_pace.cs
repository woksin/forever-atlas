using ForeverAtlas.Professions.Pace;

namespace ForeverAtlas.Specs.Professions.Pace.for_SkillPace;

public class when_readings_do_not_support_a_pace : Specification
{
    [Theory]
    [InlineData(20, null)]
    [InlineData(20, 20)]
    [InlineData(20, 5)]
    void should_not_project_a_date_without_an_increase_since_the_last_reset(int first, int? second)
    {
        var at = DateTimeOffset.UnixEpoch;
        (DateTimeOffset, int)[] readings = second is { } rank ? [(at, first), (at.AddDays(1), rank)] : [(at, first)];

        var pace = SkillPaceCalculation.Calculate(new("alchemy"), readings, 75);

        (pace.PointsPerDay, pace.Earliest, pace.Latest).ShouldEqual(((double?)null, (DateTimeOffset?)null, (DateTimeOffset?)null));
    }
}
