using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.Roster.Directory;

/// <summary>
/// Directory rows as the player's pinned sources make them (ADR 0151). The directory table stores what the merge rule
/// chose and has no pin column, so its schema is unchanged; the pinned section is read from the character on read.
/// A workspace without pins gets its rows back untouched.
/// </summary>
public static class PinnedSections
{
    public static IObservable<IEnumerable<CharacterDirectoryEntry>> Observe(WorkspaceId workspaceId, IReadModels rm) =>
        Observable.CombineLatest(
            rm.Observe<CharacterDirectoryEntry>(character => character.WorkspaceId == workspaceId && character.RetiredAt == null),
            rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId && character.Sources != null),
            (rows, characters) => (IEnumerable<CharacterDirectoryEntry>)Apply(rows, characters));

    public static async Task<CharacterDirectoryEntry[]> Current(WorkspaceId workspaceId, IReadModels rm) =>
        await Apply(await rm.Current<CharacterDirectoryEntry>(character => character.WorkspaceId == workspaceId && character.RetiredAt == null), workspaceId, rm);

    /// <summary>Applies the workspace's pins to rows that were read some other way.</summary>
    public static async Task<CharacterDirectoryEntry[]> Apply(IEnumerable<CharacterDirectoryEntry> rows, WorkspaceId workspaceId, IReadModels rm) =>
        Apply(rows, await rm.Current<CharacterDetail>(character => character.WorkspaceId == workspaceId && character.Sources != null));

    public static CharacterDirectoryEntry[] Apply(IEnumerable<CharacterDirectoryEntry> rows, IEnumerable<CharacterDetail> characters)
    {
        var pinned = characters.Where(character => character.Sources is not null).ToDictionary(character => character.Id);
        return [.. rows.Select(row => pinned.TryGetValue(row.Id, out var character) ? Apply(row, character) : row)];
    }

    // Only a pinned section is taken from the character; the others keep what the row holds.
    static CharacterDirectoryEntry Apply(CharacterDirectoryEntry row, CharacterDetail character)
    {
        var sources = character.Sources!;
        if (sources.PinnedGold is not null && character.Currency is { } gold)
        {
            row = row with
            {
                CurrencyCompleteness = gold.Completeness,
                CurrencyCopper = gold.Copper,
                CurrencyObservedAt = gold.ObservedAt,
                CurrencySource = gold.Source
            };
        }

        if (sources.PinnedBags is not null && character.Bags is { } bags)
            row = row with { BagsCompleteness = bags.Completeness, BagsObservedAt = bags.ObservedAt, BagsSource = bags.Source };
        if (sources.PinnedBank is not null && character.Bank is { } bank)
            row = row with { BankCompleteness = bank.Completeness, BankObservedAt = bank.ObservedAt, BankSource = bank.Source };
        return row;
    }
}
