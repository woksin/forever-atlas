using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Overview;

[ReadModel]
public record AccountSummary(
    int CharacterCount,
    int StaleCount,
    long? ObservedLiquidCopper,
    int CharactersWithUnknownCurrency,
    int CharactersWithUnknownBank,
    bool IsDemo,
    DateTimeOffset? LatestObservationAt)
{
    // A character observation is stale once it is more than seven days old.
    const int StaleAfterDays = 7;

    public static async Task<AccountSummary> SummaryForWorkspace(WorkspaceId workspaceId, ForeverAtlasDbContext db, TimeProvider clock)
    {
        var staleBefore = clock.GetUtcNow().AddDays(-StaleAfterDays);
        var characters = await db.CharacterDirectory.Where(character => character.WorkspaceId == workspaceId).ToArrayAsync();
        var completeCurrency = characters
            .Where(character => character.CurrencyCompleteness == SectionCompleteness.Complete && character.CurrencyCopper is not null)
            .Select(character => character.CurrencyCopper!.Value)
            .ToArray();
        return new(
            characters.Length,
            characters.Count(character => character.LastObservedAt < staleBefore),
            completeCurrency.Length == 0 ? null : completeCurrency.Sum(),
            characters.Length - completeCurrency.Length,
            characters.Count(character => character.BankCompleteness == SectionCompleteness.Unknown),
            characters.Any(character => character.IsDemo),
            characters.Max(character => (DateTimeOffset?)character.LastObservedAt));
    }
}
