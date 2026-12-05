using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity.Review;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Characters.Identity.Review.for_CharacterIdentityReview;

public class when_character_scopes_differ
{
    [Theory]
    [InlineData("Unknown")]
    [InlineData("PvP")]
    public void should_not_suggest_a_link_across_rulesets(string ruleset)
    {
        var at = new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
        var earlier = new CharacterDetail(CharacterId.New(), WorkspaceId.New(), "Earlier name", "Mage", "Human", 35, "Alliance",
            GameRegion.Unknown, "PvE", at, false, [], AccountAlias: new("fixture-account"), FirstObservedAt: at);
        var later = earlier with
        {
            Id = CharacterId.New(), Name = "Later name", Level = 36,
            FirstObservedAt = at.AddHours(1), LastObservedAt = at.AddHours(1)
        };

        CharacterIdentityReview.From([earlier, later], null).Suggestions.Length.ShouldEqual(1);
        CharacterIdentityReview.From([earlier, later with { Ruleset = new(ruleset) }], null).Suggestions.ShouldBeEmpty();
    }
}
