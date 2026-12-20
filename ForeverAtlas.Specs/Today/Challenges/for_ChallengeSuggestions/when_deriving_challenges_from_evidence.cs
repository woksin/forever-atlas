using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Today.Challenges;
using ForeverAtlas.Today.Challenges.Suggesting;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Today.Challenges.for_ChallengeSuggestions;

public class when_deriving_challenges_from_evidence : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_suggest_nothing_without_evidence_and_round_a_farm_target_down_to_the_cap(bool hasEvidence)
    {
        var week = new ChallengeWeek(new(2026, 3, 2), TimeZoneInfo.Utc);
        var end = week.Start.AddHours(-1);
        var session = FarmSessionMath.ToView(new(FarmSessionId.New(), WorkspaceId.New(), null, null, FarmSessionSource.Manual,
            FarmSessionState.Ended, end.AddHours(-1), end, null, 0, [], [], [])) with { RouteName = "Felwood", RealizedCopperPerHour = 101 };

        var suggestions = ChallengeSuggestionRules.Suggest(new() { Farms = hasEvidence ? [session] : [] }, week);

        suggestions.Entries.ShouldEqual(hasEvidence ? [new ChallengeSuggestion(new(ChallengeKind.FarmRate), 106, RouteName: "Felwood")] : []);
    }
}
