using ForeverAtlas.Today.OnThisDay;
using Memories = ForeverAtlas.Today.OnThisDay.OnThisDay;

namespace ForeverAtlas.Specs.Today.OnThisDay.for_OnThisDay;

public class when_matching_a_calendar_anniversary : Specification
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(6, true)]
    [InlineData(12, true)]
    [InlineData(24, true)]
    public void should_match_only_the_supported_intervals(int months, bool isAnniversary)
    {
        var now = new DateTimeOffset(2026, 6, 14, 12, 0, 0, TimeSpan.Zero);
        var moment = new OnThisDayMoment("boss", OnThisDayKind.BossKilled, now.AddMonths(-months));

        Memories.Pick([moment], DateOnly.FromDateTime(now.UtcDateTime), TimeZoneInfo.Utc).Any().ShouldEqual(isAnniversary);
    }
}
