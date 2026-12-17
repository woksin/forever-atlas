using ForeverAtlas.Professions.Pace;

namespace ForeverAtlas.Specs.Professions.Pace.for_SkillPace;

public class when_a_profession_was_relearned : Specification
{
    static readonly DateTimeOffset _start = new(2031, 6, 1, 0, 0, 0, TimeSpan.Zero);
    ProfessionSkillPace _pace = null!;

    void Because() => _pace = SkillPaceCalculation.Calculate(new("alchemy"), [(_start, 200), (_start.AddDays(1), 225), (_start.AddDays(2), 3), (_start.AddDays(5), 9)], 15);

    [Fact] void should_only_use_readings_since_the_drop() =>
        (_pace.PointsPerDay, _pace.Days, _pace.ReadingCount, _pace.Earliest, _pace.Latest)
            .ShouldEqual(((double?)2, 3d, 2, (DateTimeOffset?)_start.AddDays(8), (DateTimeOffset?)_start.AddDays(8)));
}
