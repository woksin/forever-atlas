using System.Globalization;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.DismissingAlert;
using ForeverAtlas.Workspaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Market.Watchlist.DismissingAlert.for_DismissWatchlistAlert;

public class when_the_price_changes_before_commit : Specification
{
    const int ItemId = 414;
    static readonly DateTimeOffset _observedAt = new(2031, 5, 4, 0, 0, 0, TimeSpan.Zero);
    readonly CommandScenario<DismissWatchlistAlert> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly MarketKey _market = MarketKey.For("eu", "pve", "alliance");
    CommandResult _result = null!;

    MarketItemId PriceId => MarketItemId.For(_market, ItemId);

    void Establish()
    {
        _scenario.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(_observedAt.AddMinutes(2)));
        _scenario.Given.ForEventSource(WatchlistEntryId.For(_workspace, _market, ItemId)).Events(
            new ItemAddedToWatchlist(_workspace, _market, ItemId),
            new WatchlistAlertThresholdSet(_workspace, _market, ItemId, 100, null));
        _scenario.Given.ForEventSource(PriceId).Events(Quote(_observedAt, 50));
        _scenario.AppendConcurrently(PriceId, Quote(_observedAt.AddMinutes(1), 200));
    }

    async Task Because()
    {
        var key = string.Create(CultureInfo.InvariantCulture, $"{PriceId.Value:N}:real:{_observedAt.UtcTicks}");
        _result = await _scenario.Execute(new(_workspace, _market, ItemId, key, false));
    }

    MarketSnapshotsObserved Quote(DateTimeOffset at, long ask) =>
        new(_market, ItemId, "Example item", ItemCategories.Other, new("test"), "test", "1", FactTypes.Community,
            at, false, [new(at, ask, null, 1, 1, null)]);

    [Fact]
    public void should_refuse_the_stale_alert_decision() => _result.ValidationResults.ShouldContain(error =>
        error.Reason == ValidationResultReason.ConcurrencyViolation && error.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_not_append_the_dismissal() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();
}
