using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.Roster.Directory;

/// <summary>
/// Directory rows with the player's pinned sources (ADR 0151) and active roles (ADR 0169). These preferences
/// are overlaid from the character document without changing the directory table schema.
/// </summary>
public static class PinnedSections
{
    public static IObservable<IEnumerable<CharacterDirectoryEntry>> Observe(WorkspaceId workspaceId, IReadModels rm) =>
        Observable.CombineLatest(
            rm.Observe<CharacterDirectoryEntry>(character => character.WorkspaceId == workspaceId && character.RetiredAt == null),
            rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
            (rows, characters) => (IEnumerable<CharacterDirectoryEntry>)Apply(rows, characters));

    public static async Task<CharacterDirectoryEntry[]> Current(WorkspaceId workspaceId, IReadModels rm) =>
        await Apply(await rm.Current<CharacterDirectoryEntry>(character => character.WorkspaceId == workspaceId && character.RetiredAt == null), workspaceId, rm);

    /// <summary>Applies the workspace's pins to rows that were read some other way.</summary>
    public static async Task<CharacterDirectoryEntry[]> Apply(IEnumerable<CharacterDirectoryEntry> rows, WorkspaceId workspaceId, IReadModels rm) =>
        Apply(rows, await rm.Current<CharacterDetail>(character => character.WorkspaceId == workspaceId));

    public static CharacterDirectoryEntry[] Apply(IEnumerable<CharacterDirectoryEntry> rows, IEnumerable<CharacterDetail> characters)
    {
        var details = characters.ToDictionary(character => character.Id);
        var aliases = details.Values.Where(character => character.LinkedInto is not null).ToLookup(character => character.LinkedInto);
        return [.. rows.Select(row => !details.TryGetValue(row.Id, out var character) ? row :
            aliases.Contains(row.Id) && row.RetiredAt is null ? ApplyLinked(row, LinkedObservations.Combine(character, aliases[row.Id])) : Apply(row, character))];
    }

    static CharacterDirectoryEntry Apply(CharacterDirectoryEntry row, CharacterDetail character) =>
        ApplyPins(ApplyRoles(row, character), character);

    static CharacterDirectoryEntry ApplyLinked(CharacterDirectoryEntry row, CharacterDetail character) => ApplyRoles(row with
    {
        LastObservedAt = character.LastObservedAt,
        Level = character.Level,
        BagsCompleteness = character.Bags?.Completeness ?? row.BagsCompleteness,
        BagsObservedAt = character.Bags?.ObservedAt ?? row.BagsObservedAt,
        BagsSource = character.Bags?.Source ?? row.BagsSource,
        BankCompleteness = character.Bank?.Completeness ?? row.BankCompleteness,
        BankObservedAt = character.Bank?.ObservedAt ?? row.BankObservedAt,
        BankSource = character.Bank?.Source ?? row.BankSource,
        CurrencyCompleteness = character.Currency?.Completeness ?? row.CurrencyCompleteness,
        CurrencyCopper = character.Currency is { } gold ? gold.Copper : row.CurrencyCopper,
        CurrencyObservedAt = character.Currency?.ObservedAt ?? row.CurrencyObservedAt,
        CurrencySource = character.Currency?.Source ?? row.CurrencySource
    }, character);

    static CharacterDirectoryEntry ApplyRoles(CharacterDirectoryEntry row, CharacterDetail character) =>
        row.RetiredAt is null && character is { RetiredAt: null, Roles: { } roles } ? row with { Roles = roles } : row;

    // Only a pinned section is taken from the character; the others keep what the row holds.
    static CharacterDirectoryEntry ApplyPins(CharacterDirectoryEntry row, CharacterDetail character)
    {
        if (character.Sources is not { } sources) return row;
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
