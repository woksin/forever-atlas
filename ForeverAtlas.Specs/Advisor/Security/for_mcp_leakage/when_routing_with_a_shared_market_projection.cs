using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Today.LoginRoute;

namespace ForeverAtlas.Specs.Advisor.Security.for_mcp_leakage;

public class when_routing_with_a_shared_market_projection : given.two_workspaces_with_canaries
{
    [Fact]
    public async Task should_not_rank_an_undercut_from_another_workspaces_scan()
    {
        const int item = 81509;
        const int ownExpiring = 81510;
        const int foreignListing = 81511;
        var alt = CharacterId.New();
        var market = MarketKey.For("US", "PvE", "Alliance");
        Rows(new CharacterDirectoryEntry(_ownCharacter, _granted, "Alpha", null, null, 42, "Alliance", "US", "PvE", _observedAt, false),
            new CharacterDirectoryEntry(alt, _granted, "Alt", null, null, 42, "Alliance", "US", "PvE", _observedAt, false),
            new CharacterDirectoryEntry(_foreignCharacter, _foreign, Canary, null, null, 42, "Alliance", "US", "PvE", _observedAt, false));
        Rows(new CharacterDetail(_ownCharacter, _granted, "Alpha", null, null, 42, "Alliance", "US", "PvE", _observedAt, false, [],
                Auctions: new(SectionCompleteness.Complete, _observedAt,
                    [new(item, 1, 1, 500, _observedAt.AddHours(12))])),
            new CharacterDetail(alt, _granted, "Alt", null, null, 42, "Alliance", "US", "PvE", _observedAt, false, [],
                Auctions: new(SectionCompleteness.Complete, _observedAt, [new(ownExpiring, 1, 2, 500, _observedAt.AddHours(4))])),
            new CharacterDetail(_foreignCharacter, _foreign, Canary, null, null, 42, "Alliance", "US", "PvE", _observedAt, false, [],
                Auctions: new(SectionCompleteness.Complete, _observedAt, [new(foreignListing, 1, 3, 500, _observedAt.AddHours(4))])));
        // An imported scan also updates the legacy item projection, which carries only the common market key.
        Rows(new ItemPrice(MarketItemId.For(market, item), market, item, Canary, "Other", 100, 100, ItemPrice.MedianOfWindow,
            null, null, null, null, null, null, null, 1, "observed", _observedAt, _observedAt, new("auctionator-scan"), FactTypes.Observed, false, []));

        var (status, route) = await ThroughBoundary(tools => tools.LoginRoute(CancellationToken.None, market.Value), db: Db, register: Register);

        Assert.Equal(200, status);
        var stop = Assert.Single(route.Stops.UntrustedObservations.Where(stop => stop.CharacterId == alt.Value));
        Assert.Contains(stop.Reasons, reason => reason.Kind == nameof(LoginReasonKind.ExpiringAuctions));
        Assert.DoesNotContain(route.Stops.UntrustedObservations.SelectMany(stop => stop.Reasons),
            reason => reason.Kind == nameof(LoginReasonKind.UndercutAuctions));
        Assert.DoesNotContain(route.Stops.UntrustedObservations, stop => stop.CharacterId == _foreignCharacter.Value);
    }
}
