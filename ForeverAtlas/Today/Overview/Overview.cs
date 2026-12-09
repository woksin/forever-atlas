using System.Reactive;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Staleness;
using ForeverAtlas.Workspaces;
using Subject = System.Reactive.Subjects.Subject;

namespace ForeverAtlas.Today.Overview;

[ReadModel]
public record AccountSummary(
    int CharacterCount,
    int StaleCount,
    Copper? ObservedLiquidCopper,
    int CharactersWithUnknownCurrency,
    int CharactersWithUnknownBank,
    bool IsDemo,
    DateTimeOffset? LatestObservationAt)
{
    // A character observation is stale once it is more than seven days old; see StalenessLimits.
    const int StaleAfterDays = StalenessLimits.CharacterSectionDays;

    public static ISubject<AccountSummary> SummaryForWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        Subject.Create<AccountSummary>(Observer.Create<AccountSummary>(_ => { }), CharacterDirectoryEntry.CharactersInWorkspace(workspaceId, rm)
            .Select(observation => FromCharacters(observation.ToArray(), clock.GetUtcNow())));

    internal static AccountSummary FromCharacters(CharacterDirectoryEntry[] characters, DateTimeOffset now)
    {
        var staleBefore = now.AddDays(-StaleAfterDays);
        var completeCurrency = characters
            .Where(character => character.CurrencyCompleteness == SectionCompleteness.Complete && character.CurrencyCopper is not null)
            .Select(character => character.CurrencyCopper!.Value)
            .ToArray();
        return new AccountSummary(
            characters.Length,
            characters.Count(character => character.LastObservedAt < staleBefore),
            completeCurrency.Length == 0 ? null : new Copper(completeCurrency.Sum()),
            characters.Length - completeCurrency.Length,
            characters.Count(character => character.BankCompleteness == SectionCompleteness.Unknown),
            characters.Any(character => character.IsDemo),
            characters.Max(character => (DateTimeOffset?)character.LastObservedAt));
    }
}
