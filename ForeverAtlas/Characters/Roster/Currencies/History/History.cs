using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Roster.Currencies.History;

/// <summary>
/// Retained dated currency balance observations of one character, oldest first, so a period can compare two of them.
/// Undated and unknown observations are not kept: they cannot be placed in a period. Missing rows are never zero.
/// </summary>
[ReadModel]
public record CharacterCurrencyHistory(CharacterId Id, IEnumerable<CurrencyHistorySnapshot> Snapshots)
{
    public const int MaximumSnapshots = 32;

    public static CharacterCurrencyHistory Reduce(CurrencyBalancesObserved observed, CharacterCurrencyHistory? current, EventContext context) =>
        With(current, context, observed.Completeness, observed.ObservedAt, observed.Source,
            observed.Balances.Select(balance => new CurrencyHistoryRow(balance.CurrencyId, balance.Name, balance.Quantity)));

    /// <summary>Legacy rows carried with the money observation, unless the same payload has independent balances.</summary>
    public static CharacterCurrencyHistory? Reduce(CurrencyObserved observed, CharacterCurrencyHistory? current, EventContext context) =>
        observed.HasIndependentBalances || observed.Currencies is null || !observed.Currencies.Any() ? current
            : With(current, context, SectionCompleteness.Partial, observed.ObservedAt, observed.Source,
                observed.Currencies.Select(row => new CurrencyHistoryRow(row.CurrencyId, row.Name, row.Quantity)));

    public static CharacterCurrencyHistory? Reduce(WorkspaceItemRemoved removed, CharacterCurrencyHistory? current) => null;
    public static CharacterCurrencyHistory? Reduce(CharacterRemovedWithWorkspace removed, CharacterCurrencyHistory? current) => null;

    public static ISubject<IEnumerable<CharacterCurrencyHistory>> CurrencyHistoryInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        Observable.CombineLatest(
            rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
            rm.Observe<CharacterCurrencyHistory>(null),
            (characters, histories) => LinkedObservations.ForActive(characters, histories, history => history.Id, Combine).ToArray().AsEnumerable())
            .AsLiveQuery();

    static CharacterCurrencyHistory? Combine(CharacterId id, CharacterCurrencyHistory[] histories) => histories.Length == 0 ? null :
        new(id, [.. histories.SelectMany(history => history.Snapshots).DistinctBy(snapshot => (snapshot.Source, snapshot.ObservedAt))
            .OrderBy(snapshot => snapshot.ObservedAt)]);

    static CharacterCurrencyHistory With(CharacterCurrencyHistory? current, EventContext context, SectionCompleteness completeness,
        DateTimeOffset? observedAt, string? source, IEnumerable<CurrencyHistoryRow> rows)
    {
        var id = new CharacterId(Guid.Parse(context.EventSourceId.Value));
        if (completeness == SectionCompleteness.Unknown || observedAt is null) return current ?? new(id, []);
        var incoming = new CurrencyHistorySnapshot(observedAt.Value, source, completeness == SectionCompleteness.Complete, [.. rows]);
        var snapshots = (current?.Snapshots ?? []).Where(snapshot => snapshot.ObservedAt != incoming.ObservedAt || snapshot.Source != incoming.Source)
            .Append(incoming).OrderBy(snapshot => snapshot.ObservedAt).TakeLast(MaximumSnapshots).ToArray();
        return new(id, snapshots);
    }
}

/// <param name="Source">The original source of the observation; balances from different sources are never compared.</param>
/// <param name="IsComplete">Whether the observation claims to list every currency. A missing row is still not a zero.</param>
public record CurrencyHistorySnapshot(DateTimeOffset ObservedAt, string? Source, bool IsComplete, CurrencyHistoryRow[] Balances);

public record CurrencyHistoryRow(int CurrencyId, string? Name, long Quantity);
