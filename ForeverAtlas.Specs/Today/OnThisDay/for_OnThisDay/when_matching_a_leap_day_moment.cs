using ForeverAtlas.Today.OnThisDay;
using Memories = ForeverAtlas.Today.OnThisDay.OnThisDay;

namespace ForeverAtlas.Specs.Today.OnThisDay.for_OnThisDay;

public class when_matching_a_leap_day_moment : Specification
{
    [Theory]
    [InlineData(2025, 2, 28, 12)]
    [InlineData(2025, 3, 1, 0)]
    [InlineData(2028, 2, 28, 0)]
    [InlineData(2028, 2, 29, 48)]
    public void should_match_the_local_leap_day_or_february_28_in_non_leap_years(int year, int month, int day, int months)
    {
        var moment = new OnThisDayMoment("zone", OnThisDayKind.FirstZoneVisit, new(2024, 2, 28, 23, 30, 0, TimeSpan.Zero));
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");

        var matchedMonths = Memories.Pick([moment], new(year, month, day), zone).SingleOrDefault()?.Months ?? 0;
        matchedMonths.ShouldEqual(months);
    }
}
