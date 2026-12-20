using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Recap.Feats;
using ForeverAtlas.Workspaces;
using AtlasFeats = ForeverAtlas.Recap.Feats.Feats;

namespace ForeverAtlas.Specs.Recap.Feats.for_Feats;

public class when_farm_sessions_have_ended : Specification
{
    static readonly DateTimeOffset _start = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();

    [Theory]
    [InlineData(10, 10)]
    [InlineData(7, null)]
    public void should_report_progress_and_date_the_tenth_session(int count, int? earnedDay)
    {
        var evidence = new FeatEvidence(TimeZoneInfo.Utc)
        {
            Farms = Enumerable.Range(1, count).Select(day => Session(day)).Append(Session(count + 1, sample: true)),
        };
        var grinder = AtlasFeats.Evaluate(evidence, _start.AddDays(12)).Entries.Single(feat => feat.Id == FeatId.Grinder);
        var bronze = grinder.Tiers.Single(tier => tier.Medal == FeatMedal.Bronze);

        (grinder.Progress, bronze.Target, bronze.EarnedAt).ShouldEqual(
            ((decimal?)count, 10m, earnedDay is { } day ? _start.AddDays(day) : (DateTimeOffset?)null));
    }

    FarmSessionView Session(int day, bool sample = false)
    {
        var end = _start.AddDays(day);
        return FarmSessionMath.ToView(new(FarmSessionId.New(), _workspace, null, null, FarmSessionSource.Manual,
            FarmSessionState.Ended, end.AddHours(-1), end, null, 0, [], [], [], IsSample: sample));
    }
}
