using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Deaths.Observing;
using ForeverAtlas.Characters.Deaths.Summary;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Characters.Deaths.Summary.for_DeathSummary;

public class when_summarizing_retained_deaths : Specification
{
    static readonly DateTimeOffset _at = new(2026, 1, 12, 12, 0, 0, TimeSpan.Zero);
    ObservedDeath[] _records = [];
    DeathSummary _summary = null!;

    void Establish() => _records =
    [
        new("first", _at.AddDays(-12), 9, "Forest"),
        new("second", _at.AddDays(-11), 10),
        .. Enumerable.Range(1, 10).Select(day => new ObservedDeath($"lake-{day}", _at.AddDays(-day), Zone: "Lake"))
    ];

    void Because()
    {
        var character = new CharacterDetail(CharacterId.New(), WorkspaceId.New(), "Rowan", null, null, 10, null, "EU", "PvE", _at, false, []);
        var deaths = new CharacterDeaths(character.Id, character.WorkspaceId, _at, _records);
        _summary = DeathSummary.Summarize([character], [deaths], []);
    }

    [Fact] void should_keep_unrecorded_zones_separate() =>
        _summary.ByZone.AsEnumerable().ShouldEqual([new("Lake", 10), new(null, 1), new("Forest", 1)]);

    [Fact] void should_put_nine_and_ten_into_different_bands_and_keep_unknown_levels() =>
        _summary.ByLevelBand.AsEnumerable().ShouldEqual([new(0, 1), new(10, 1), new(null, 10)]);

    [Fact] void should_only_list_the_ten_latest_deaths_most_recent_first() =>
        _summary.RecentDeaths.Select(row => row.Death.RecordId).ShouldEqual(
            ["lake-1", "lake-2", "lake-3", "lake-4", "lake-5", "lake-6", "lake-7", "lake-8", "lake-9", "lake-10"]);
}
