using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Recap.Chapter;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Recap.Chapter.for_ChapterActivity;

public class when_recapping_a_partially_recorded_span : Specification
{
    ChapterSpan _span = null!;
    FarmSessionView _farm = null!;
    LedgerLine[] _cash = [];
    ChapterRecap _recap = null!;

    void Establish()
    {
        // Oslo changes to summer time on March 29, 2026, so these three local days are only 71 hours.
        _span = ChapterSpan.Parse("2026-03-28", "2026-03-30", "Europe/Oslo", DateTimeOffset.Parse("2026-04-01T00:00:00Z"))!;
        FarmSession farm = new(FarmSessionId.New(), WorkspaceId.New(), null, null, FarmSessionSource.AddonTelemetry,
            FarmSessionState.Ended, DateTimeOffset.Parse("2026-03-27T22:30:00Z"), DateTimeOffset.Parse("2026-03-27T23:30:00Z"),
            null, 600, [], [], []);
        _farm = FarmSessionMath.ToView(farm);
        _cash =
        [
            Cash("2026-03-27T22:59:59Z", 40),
            Cash("2026-03-27T23:00:00Z", 10),
            Cash("2026-03-28T22:59:59Z", 20),
            Cash("2026-03-30T21:59:59Z", 30),
            Cash("2026-03-30T22:00:00Z", 50),
            Cash("2026-03-29T14:00:00Z", 100) with { Status = LedgerLineStatus.LinkedDuplicate },
            Cash("2026-03-29T14:00:00Z", 200) with { IsSample = true }
        ];
    }

    void Because() => _recap = ChapterActivity.Build(_span, _cash, [_farm], new(_span, [], [], [], [], [], []), null, []);

    [Fact]
    void should_total_only_counted_cash_inside_the_local_dates() => _recap.ObservedCash.Kinds.Single().Copper.ShouldEqual(60L);

    [Fact]
    void should_count_distinct_days_with_evidence_not_the_days_between_them() => _recap.ObservedCash.Coverage.ShouldEqual(new ChapterCoverage(2, 3));

    [Fact]
    void should_keep_farming_time_unknown_when_pauses_cannot_be_assigned_to_either_side_of_the_boundary() =>
        (_recap.ObservedFarming.ActiveSeconds, _recap.ObservedFarming.HasUncountedTime).ShouldEqual(((long?)null, true));

    static LedgerLine Cash(string at, long copper) => new(at, LedgerOrigin.AuctionMail, Guid.Empty, null, DateTimeOffset.Parse(at),
        CashDirection.Income, LedgerCategory.AuctionSale, copper, null);
}
