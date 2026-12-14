using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_ForeverAtlasSavedVariablesNormalizer;

public class when_reading_auction_posts : Specification
{
    NormalizationResult _result = null!;

    void Because() => _result = ForeverAtlasSavedVariablesNormalizer.Normalize(LuaDataParser.Parse("""
        ForeverAtlasDB = {
          schema = 1, addonVersion = "0.2", accountToken = "fixture-account", deviceId = "fixture-device",
          exportGeneration = 1, gameBuild = "Classic", exportedAt = 1764849300,
          characters = {
            seller = { name = "Fixture Seller", observedAt = 1764849300, sections = {
              auctionPosts = { completeness = "partial", observedAt = 1764849300, posts = {
                { itemId = 2770, quantity = 5, durationHours = 24, startCopper = 100, depositCopper = 0, postedAt = 1764849200 },
              } },
            } },
          },
        }
        """, LuaParseLimits.Default).Values!);

    [Fact]
    public void should_keep_the_post_terms_and_leave_unobserved_prices_unknown() =>
        _result.AccountExport!.Characters.Single().Sections.AuctionPosts!.Posts!.Single().ShouldEqual(
            new ObservedAuctionPost
            {
                ItemId = 2770,
                Quantity = 5,
                DurationHours = 24,
                StartCopper = 100,
                DepositCopper = 0,
                PostedAt = DateTimeOffset.FromUnixTimeSeconds(1764849200)
            });
}
