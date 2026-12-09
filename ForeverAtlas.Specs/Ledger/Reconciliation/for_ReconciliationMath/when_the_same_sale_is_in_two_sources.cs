using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Reconciliation.Candidates;
using ForeverAtlas.Ledger.Statement;

namespace ForeverAtlas.Specs.Ledger.Reconciliation.for_ReconciliationMath;

public class when_the_same_sale_is_in_two_sources : Specification
{
    static readonly DateTimeOffset _at = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    static readonly string _entry = $"entry:{Guid.NewGuid():N}";
    static readonly string _farm = $"farm:{Guid.NewGuid():N}:0";
    static readonly string _late = $"entry:{Guid.NewGuid():N}";
    static readonly string _otherAmount = $"farm:{Guid.NewGuid():N}:1";

    static LedgerLine Line(string key, LedgerOrigin origin, DateTimeOffset at, long copper) =>
        new(key, origin, Guid.NewGuid(), null, at, CashDirection.Income, LedgerCategory.AuctionSale, copper, null);

    DuplicateCandidate[] _candidates = [];
    DuplicateCandidate[] _afterDismissal = [];

    void Because()
    {
        LedgerLine[] lines =
        [
            Line(_entry, LedgerOrigin.ManualEntry, _at, 5000),
            Line(_farm, LedgerOrigin.FarmSession, _at.AddHours(1), 5000),
            Line(_late, LedgerOrigin.ManualEntry, _at.AddHours(72), 5000),
            Line(_otherAmount, LedgerOrigin.FarmSession, _at, 4999)
        ];
        _candidates = ReconciliationMath.Candidates(lines, null);
        _afterDismissal = ReconciliationMath.Candidates(
            lines, new(Guid.NewGuid(), Guid.NewGuid(), [], [CashFlowKeys.PairKey(_farm, _entry)], []));
    }

    [Fact] public void should_suggest_the_pair_within_the_window_once() => _candidates.Single(candidate => candidate.PairKey == CashFlowKeys.PairKey(_entry, _farm)).ShouldNotBeNull();
    [Fact] public void should_not_suggest_other_amounts_or_lines_outside_the_window() => _candidates.Length.ShouldEqual(1);
    [Fact] public void should_not_suggest_a_dismissed_pair_again() => _afterDismissal.Length.ShouldEqual(0);
}
