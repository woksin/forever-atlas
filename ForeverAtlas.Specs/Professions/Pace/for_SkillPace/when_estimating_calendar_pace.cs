using ForeverAtlas.Professions.Pace;

namespace ForeverAtlas.Specs.Professions.Pace.for_SkillPace;

public class when_estimating_calendar_pace : Specification
{
    static readonly DateTimeOffset _start = new(2031, 6, 1, 0, 0, 0, TimeSpan.Zero);
    ProfessionSkillPace _pace = null!;

    void Because() => _pace = SkillPaceCalculation.Calculate(new("alchemy"), [(_start, 150), (_start.AddDays(3), 180), (_start.AddDays(6), 210)], 300, [200, 250, 225]);

    [Fact] void should_report_the_median_days_per_point_as_a_daily_pace_with_its_observation_window() =>
        (_pace.PointsPerDay, _pace.Days, _pace.ReadingCount).ShouldEqual(((double?)10, 6d, 3));

    [Fact] void should_project_the_fastest_and_slowest_spans_from_the_last_reading() =>
        (_pace.Target, _pace.Earliest, _pace.Latest).ShouldEqual(((int?)225, (DateTimeOffset?)_start.AddDays(7), (DateTimeOffset?)_start.AddDays(8)));
}
