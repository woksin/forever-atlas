using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Recap.Feats;
using ForeverAtlas.Today.Challenges;
using ForeverAtlas.Today.Challenges.Accepting;
using ForeverAtlas.Today.Challenges.Progress;
using ForeverAtlas.Workspaces;
using AtlasFeats = ForeverAtlas.Recap.Feats.Feats;

namespace ForeverAtlas.Specs.Today.Challenges.for_WeeklyChallengeProgress;

public class when_farm_sessions_end_around_the_week_boundary : Specification
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly ChallengeWeek _week = new(new(2026, 3, 2), TimeZoneInfo.CreateCustomTimeZone("GMT-5", TimeSpan.FromHours(-5), "GMT-5", "GMT-5"));

    [Fact]
    public void should_count_only_a_matching_session_that_ended_during_the_week_and_credit_the_feat()
    {
        var accepted = new WeeklyChallengeAccepted(_workspace, new(Guid.NewGuid()), _week.Key, new(ChallengeKind.FarmRate), 180, null, "Felwood");
        var end = _week.Start.AddMinutes(10);
        var farms = new[] { Session(_week.Start.AddTicks(-1), 500), Session(end, 200), Session(_week.End, 600), Session(end, 700, "Other") };
        var now = _week.End.AddDays(2);

        var progress = ChallengeProgressRules.Evaluate(accepted, new() { Farms = farms }, _week, now);
        var feat = AtlasFeats.Evaluate(new(_week.Zone) { Farms = farms, WeeklyChallenges = [accepted] }, now)
            .Entries.Single(entry => entry.Id == FeatId.Challenger);

        (progress.Progress, progress.CompletedAt).ShouldEqual((200L, (DateTimeOffset?)end));
        feat.Tiers.Single(tier => tier.Medal == FeatMedal.Bronze).EarnedAt.ShouldEqual(end);
    }

    FarmSessionView Session(DateTimeOffset end, long rate, string route = "Felwood") =>
        FarmSessionMath.ToView(new(FarmSessionId.New(), _workspace, null, null, FarmSessionSource.Manual, FarmSessionState.Ended,
            end.AddHours(-1), end, null, 0, [], [], [])) with { RouteName = route, RealizedCopperPerHour = rate };
}
