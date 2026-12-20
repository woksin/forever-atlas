using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.PlaySessions.Listing;
using ForeverAtlas.Recap.Feats;
using AtlasFeats = ForeverAtlas.Recap.Feats.Feats;

namespace ForeverAtlas.Specs.Recap.Feats.for_Feats;

public class when_reading_play_weeks : Specification
{
    static readonly DateTimeOffset _monday = new(2026, 1, 5, 0, 0, 0, TimeSpan.Zero);
    readonly CharacterId _character = new(Guid.NewGuid());

    [Theory]
    [InlineData(false, null, null)]
    [InlineData(true, 1, 2)]
    public void should_distinguish_an_unknown_streak_from_runs_of_observed_weeks(bool hasReceipts, int? current, int? best)
    {
        // 02:00 UTC is local Sunday; 06:00 UTC is Monday. Two receipts on the latter day still count once.
        var zone = TimeZoneInfo.CreateCustomTimeZone("Weekly review", TimeSpan.FromHours(-5), "Weekly review", "Weekly review");
        var evidence = new FeatEvidence(zone)
        {
            Receipts = hasReceipts ? [Receipt(1, 2), Receipt(1, 6), Receipt(1, 7), Receipt(4, 2)] : [],
        };

        AtlasFeats.Evaluate(evidence, _monday.AddDays(28).AddHours(6)).Streak.ShouldEqual(new PlayWeekStreak(current, best));
    }

    CharacterPlayReceipt Receipt(int week, int hour)
    {
        var end = _monday.AddDays(week * 7).AddHours(hour);
        return new(_character, new("Test"), false, new($"receipt-{week}-{hour}", end.AddHours(-1), end,
            CoinCopper: null, XpDelta: null, LevelDelta: null, BagItemDelta: null, DurabilityDelta: null, Deaths: null, PlayedTime: null, Reputation: null));
    }
}
