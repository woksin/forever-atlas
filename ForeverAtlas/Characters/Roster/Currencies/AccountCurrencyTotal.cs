using System.Reactive.Linq;
using Cratis.Arc.Queries.ModelBound;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using Account = ForeverAtlas.Accounts.Import.AccountAlias;

namespace ForeverAtlas.Characters.Roster.Currencies;

/// <summary>A sum of observed balances, not an assertion about characters without a row for that currency.</summary>
[ReadModel]
public record AccountCurrencyTotal(
    string AccountAlias,
    string Region,
    string Ruleset,
    bool IsDemo,
    int CurrencyId,
    string? Name,
    decimal Quantity,
    int CharactersObserved,
    int CharactersInScope,
    DateTimeOffset? OldestObservedAt,
    bool HasUndatedBalances)
{
    [Path("/api/characters/roster/detail/currency-totals-in-workspace")]
    public static ISubject<IEnumerable<AccountCurrencyTotal>> CurrencyTotalsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        LinkedObservations.Observe(workspaceId, rm)
            .Select(FromCharacters)
            .AsLiveQuery();

    internal static IEnumerable<AccountCurrencyTotal> FromCharacters(IEnumerable<CharacterDetail> characters) =>
        characters.Where(character => character.AccountAlias is not null && character.AccountAlias != Account.Unknown)
            .GroupBy(character => (Alias: character.AccountAlias!.Value, Region: character.Region.Value, Ruleset: character.Ruleset.Value, character.IsDemo))
            .OrderBy(account => account.Key.Alias, StringComparer.OrdinalIgnoreCase)
            .ThenBy(account => account.Key.Region, StringComparer.Ordinal)
            .ThenBy(account => account.Key.Ruleset, StringComparer.Ordinal).ThenBy(account => account.Key.IsDemo)
            .SelectMany(TotalsFor);

    static IEnumerable<AccountCurrencyTotal> TotalsFor(IGrouping<(string Alias, string Region, string Ruleset, bool IsDemo), CharacterDetail> account)
    {
        var inScope = account.Count();
        var (alias, region, ruleset, isDemo) = account.Key;
        var byCurrency = account.OrderBy(character => character.Id.Value).SelectMany(character =>
        {
            var snapshot = character.ObservedBalances();
            return snapshot is null || snapshot.Completeness == SectionCompleteness.Unknown
                ? Enumerable.Empty<(ObservedCurrencyBalance Balance, DateTimeOffset? ObservedAt)>()
                : snapshot.Balances.Select(balance => (Balance: balance, snapshot.ObservedAt));
        }).GroupBy(row => row.Balance.CurrencyId).OrderBy(group => group.Key);

        foreach (var currency in byCurrency)
        {
            var name = currency.OrderByDescending(row => row.ObservedAt).Select(row => row.Balance.Name)
                .FirstOrDefault(name => !string.IsNullOrWhiteSpace(name));
            yield return new(alias, region, ruleset, isDemo, currency.Key, name,
                currency.Sum(row => (decimal)row.Balance.Quantity), currency.Count(), inScope,
                currency.Min(row => row.ObservedAt), currency.Any(row => row.ObservedAt is null));
        }
    }
}
