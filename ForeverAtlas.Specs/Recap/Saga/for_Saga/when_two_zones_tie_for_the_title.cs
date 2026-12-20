using ForeverAtlas.Characters.Journey;
using AtlasSaga = ForeverAtlas.Recap.Saga.Saga;

namespace ForeverAtlas.Specs.Recap.Saga.for_Saga;

public class when_two_zones_tie_for_the_title : Specification
{
    [Theory]
    [InlineData("Ashenvale", "Felwood")]
    [InlineData("Felwood", "Ashenvale")]
    public void should_choose_the_ordinal_first_zone_regardless_of_input_order(string first, string second)
    {
        var date = new DateTimeOffset(2026, 2, 15, 0, 0, 0, TimeSpan.Zero);
        var chapter = AtlasSaga.Build(TimeZoneInfo.Utc, date, new()
        {
            Journey = [new("first", JourneyMomentKind.ZoneFirstVisited, date, first, null, null),
                new("second", JourneyMomentKind.ZoneFirstVisited, date, second, null, null)],
        }).Single();

        chapter.Zone.ShouldEqual("Ashenvale");
    }
}
