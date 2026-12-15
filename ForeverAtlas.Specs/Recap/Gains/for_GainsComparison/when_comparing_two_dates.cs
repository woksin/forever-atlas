using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Reputation.ObservationHistory;
using ForeverAtlas.Recap.Gains;

namespace ForeverAtlas.Specs.Recap.Gains.for_GainsComparison;

public class when_comparing_two_dates : Specification
{
    static readonly DateTimeOffset _fromEnd = new(2031, 6, 1, 23, 59, 59, TimeSpan.Zero);
    static readonly DateTimeOffset _toEnd = new(2031, 6, 8, 23, 59, 59, TimeSpan.Zero);

    ObservedChange _gold = null!;
    ObservedChange _beforeFirstObservation = null!;
    ObservedChange _onlyEarlier = null!;
    ReputationGains _reputation = null!;

    void Because()
    {
        DatedFigure[] gold =
        [
            new(new(2031, 5, 30, 10, 0, 0, TimeSpan.Zero), 1000),
            new(new(2031, 6, 1, 20, 0, 0, TimeSpan.Zero), 5000),
            new(new(2031, 6, 5, 20, 0, 0, TimeSpan.Zero), 7000),
            new(new(2031, 6, 9, 1, 0, 0, TimeSpan.Zero), 99999),
        ];
        _gold = GainsComparison.Compare(gold, _fromEnd, _toEnd);
        _beforeFirstObservation = GainsComparison.Compare(gold, new(2031, 5, 1, 0, 0, 0, TimeSpan.Zero), _toEnd);
        _onlyEarlier = GainsComparison.Compare(gold.Take(2), _fromEnd, _toEnd);
        _reputation = GainsComparison.CompareReputation(
        [
            new(new(2031, 6, 1, 8, 0, 0, TimeSpan.Zero), [new(729, ReputationStanding.Friendly, 1000, 6000), new(1, ReputationStanding.Neutral, 10, 3000)]),
            new(new(2031, 6, 7, 8, 0, 0, TimeSpan.Zero), [new(729, ReputationStanding.Friendly, 1500, 6000), new(1, ReputationStanding.Neutral, 10, 3000)]),
        ], _fromEnd, _toEnd);
    }

    [Fact] void should_use_the_latest_observation_on_or_before_each_date() => (_gold.From, _gold.To, _gold.Change).ShouldEqual((5000L, 7000L, 2000L));
    [Fact] void should_not_report_a_change_when_the_first_date_has_no_observation() =>
        (_beforeFirstObservation.FromAt, _beforeFirstObservation.Change).ShouldEqual(((DateTimeOffset?)null, (long?)null));
    [Fact] void should_not_report_a_change_when_the_last_observation_is_not_newer() => _onlyEarlier.Change.ShouldEqual(0L);
    [Fact] void should_list_only_factions_that_changed() => _reputation.Factions.Select(row => (row.FactionId, row.Change)).ShouldEqual([(729, (long?)500)]);
}
