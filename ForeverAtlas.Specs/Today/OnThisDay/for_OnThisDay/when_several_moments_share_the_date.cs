using ForeverAtlas.Today.OnThisDay;
using Memories = ForeverAtlas.Today.OnThisDay.OnThisDay;

namespace ForeverAtlas.Specs.Today.OnThisDay.for_OnThisDay;

public class when_several_moments_share_the_date : Specification
{
    Anniversary[] _picked = [];

    void Because() => _picked = Memories.Pick([
        new("recent", OnThisDayKind.LevelReached, new(2026, 3, 14, 12, 0, 0, TimeSpan.Zero)),
        new("boss", OnThisDayKind.BossKilled, new(2025, 6, 14, 12, 0, 0, TimeSpan.Zero)),
        new("level", OnThisDayKind.LevelReached, new(2025, 6, 14, 12, 0, 0, TimeSpan.Zero)),
        new("wrong-month", OnThisDayKind.LevelReached, new(2025, 10, 14, 12, 0, 0, TimeSpan.Zero)),
        new("wrong-day", OnThisDayKind.LevelReached, new(2024, 6, 13, 12, 0, 0, TimeSpan.Zero)),
        new("feat", OnThisDayKind.FeatEarned, new(2024, 6, 14, 12, 0, 0, TimeSpan.Zero)),
        new("death", OnThisDayKind.Death, new(2023, 6, 14, 12, 0, 0, TimeSpan.Zero)),
        new("future", OnThisDayKind.LevelReached, new(2027, 6, 14, 12, 0, 0, TimeSpan.Zero)),
    ], new(2026, 6, 14), TimeZoneInfo.Utc);

    [Fact]
    public void should_keep_at_most_three_sorted_by_longest_anniversary_then_kind() =>
        _picked.Select(entry => (entry.Months, entry.Moment.Key)).ShouldEqual([(24, "feat"), (12, "level"), (12, "boss")]);

    [Fact]
    public void should_not_surface_deaths_even_when_they_have_the_longest_anniversary() =>
        _picked.ShouldNotContain(entry => entry.Moment.Kind == OnThisDayKind.Death);
}
