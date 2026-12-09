using System.Reactive.Linq;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities.Alerts;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Providers.Auctionator;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Workspaces;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Market.Opportunities.Alerts.for_OpportunityAlerts;

public class when_a_watched_ask_is_observed : Specification
{
    static readonly DateTimeOffset _now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
    static readonly MarketKey _market = MarketKey.For("eu", "pvp", "horde");
    readonly WorkspaceId _workspace = WorkspaceId.New();

    [Theory]
    [InlineData(9, "below")]
    [InlineData(10, "below")]
    [InlineData(11, null)]
    [InlineData(29, null)]
    [InlineData(30, "above")]
    [InlineData(31, "above")]
    public void should_match_the_inclusive_copper_band(int ask, string? direction) =>
        (OpportunityAlert.Qualify(Watch(), Scan(ask, _now), null, "Linen", _now)?.Direction).ShouldEqual(direction);

    [Theory]
    [InlineData(14, false, FactTypes.Observed, false, true)]
    [InlineData(15, false, FactTypes.Observed, false, false)]
    [InlineData(-1, false, FactTypes.Observed, false, false)]
    [InlineData(0, true, FactTypes.Observed, false, false)]
    [InlineData(0, false, FactTypes.Inferred, false, false)]
    [InlineData(0, false, FactTypes.Observed, true, false)]
    public void should_require_recent_dated_real_evidence_from_this_workspace(int ageMinutes, bool fixture, string fact, bool other, bool qualifies)
    {
        var scan = Scan(9, _now.AddMinutes(-ageMinutes), fixture, fact, other ? WorkspaceId.New() : _workspace);
        var alert = OpportunityAlert.Qualify(Watch(), scan, null, null, _now);
        (alert is not null).ShouldEqual(qualifies);
        if (alert is not null) alert.ValidUntil.ShouldEqual(scan.Sources[0].ObservedAt.AddMinutes(15));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void should_respect_existing_watch_snooze_and_dismissal(bool snooze)
    {
        var dismissal = new AlertDismissal(snooze ? _now.AddMinutes(-1) : _now, snooze ? _now.AddHours(1) : null);
        (OpportunityAlert.Qualify(Watch(), Scan(9, _now), dismissal, null, _now) is null).ShouldBeTrue();
    }

    [Fact]
    public async Task should_remove_the_live_alert_at_expiry_without_a_second_scan()
    {
        var clock = new FakeTimeProvider(_now);
        var alert = OpportunityAlert.Qualify(Watch(), Scan(9, _now.AddMinutes(-14)), null, null, _now)!;
        var expired = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = OpportunityAlert.UntilExpiry([alert], clock).Subscribe(rows =>
        {
            if (!rows.Any()) expired.TrySetResult();
        });

        clock.Advance(TimeSpan.FromSeconds(59));
        expired.Task.IsCompleted.ShouldBeFalse();
        clock.Advance(TimeSpan.FromSeconds(1));
        await expired.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    WatchlistEntry Watch() => new(WatchlistEntryId.For(_workspace, _market, 414), _workspace, _market, 414, 10, 30, _now);

    WorkspaceItemScan Scan(long ask, DateTimeOffset at, bool fixture = false, string fact = FactTypes.Observed, WorkspaceId? workspace = null)
    {
        workspace ??= _workspace;
        var source = new AuctionSourceObservation(AuctionatorScanProvider.Id, fixture, "known-house", "1", fact,
            at, at, at, ask, null, null, []);
        return new(WorkspaceScanItemId.For(workspace, _market, 414), workspace, _market, 414, [source]);
    }
}
