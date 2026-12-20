using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.PlaySessions.Listing;
using ForeverAtlas.Agenda.PlaySessions.Observing;
using ForeverAtlas.Characters.Deaths.Summary;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Characters.Deaths.Summary.for_DeathSummary;

public class when_only_some_receipts_support_a_rate : Specification
{
    static readonly DateTimeOffset _at = new(2026, 1, 12, 12, 0, 0, TimeSpan.Zero);
    DeathSummary _summary = null!;

    void Because()
    {
        var character = new CharacterDetail(CharacterId.New(), WorkspaceId.New(), "Rowan", null, null, 10, null, "EU", "PvE", _at, false, []);
        var sessions = new CharacterPlaySessions(new(Guid.NewGuid()), character.WorkspaceId, character.Id,
            [Receipt(1, 3, 1800), Receipt(2, 0, 3600), Receipt(3, 10, null), Receipt(4, 5, 0), Receipt(5, null, 7200)]);
        _summary = DeathSummary.Summarize([character], [], [sessions]);
    }

    [Fact] void should_compute_the_rate_from_paired_readings_including_reported_zero_deaths() =>
        _summary.DeathsPerPlayedHour.ShouldEqual((double?)2);

    static PlaySessionReceipt Receipt(int day, int? deaths, long? playedSeconds)
    {
        var start = _at.AddDays(-day);
        var end = start.AddHours(2);
        return new($"receipt-{day}", start, end, null, null, null, null, null, deaths,
            playedSeconds is { } seconds ? new(start, end, seconds) : null, null);
    }
}
