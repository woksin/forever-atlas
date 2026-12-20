using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journey;
using ForeverAtlas.Recap.Saga;
using AtlasSaga = ForeverAtlas.Recap.Saga.Saga;

namespace ForeverAtlas.Specs.Recap.Saga.for_Saga;

public class when_a_month_has_no_evidence : Specification
{
    static readonly DateTimeOffset _start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    SagaChapter[] _chapters = [];

    void Because() => _chapters = AtlasSaga.Build(TimeZoneInfo.Utc, _start.AddMonths(4), new()
    {
        Journey = [new("level", JourneyMomentKind.LevelReached, _start, null, 2, null), new("visit", JourneyMomentKind.ZoneFirstVisited, _start.AddMonths(2), "Felwood", null, null)],
        Played = [new("only-reading", ProgressSnapshotReason.Played, _start.AddMonths(1), Level: 2)],
    });

    [Fact] void should_omit_the_month_without_a_retained_change() =>
        _chapters.Select(chapter => chapter.Month).ToArray().ShouldEqual(["2026-03", "2026-01"]);
}
