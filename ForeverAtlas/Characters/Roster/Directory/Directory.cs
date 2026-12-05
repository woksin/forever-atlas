using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Onboarding.Setup.Mapping;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ForeverAtlas.Characters.Roster.Directory;

[ReadModel]
public record CharacterDirectoryEntry(
    CharacterId Id,
    WorkspaceId WorkspaceId,
    CharacterName Name,
    string? Class,
    string? Race,
    int? Level,
    string? Faction,
    GameRegion Region,
    GameRuleset Ruleset,
    DateTimeOffset LastObservedAt,
    bool IsDemo,
    SectionCompleteness BagsCompleteness = SectionCompleteness.Unknown,
    SectionCompleteness BankCompleteness = SectionCompleteness.Unknown,
    SectionCompleteness CurrencyCompleteness = SectionCompleteness.Unknown,
    Copper? CurrencyCopper = null,
    DateTimeOffset? CurrencyObservedAt = null,
    DateTimeOffset? BagsObservedAt = null,
    DateTimeOffset? BankObservedAt = null,
    string? BagsSource = null,
    string? BankSource = null,
    string? CurrencySource = null,
    string? SectionSources = null)
{
    public static ISubject<IEnumerable<CharacterDirectoryEntry>> CharactersInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<CharacterDirectoryEntry>(character => character.WorkspaceId == workspaceId);

    public static CharacterDirectoryEntry? Reduce(WorkspaceItemRemoved removed, CharacterDirectoryEntry? current) => null;

    public static CharacterDirectoryEntry? Reduce(CharacterContextSet mapping, CharacterDirectoryEntry? current) => current is null ? null : current with
    {
        Region = mapping.Region ?? current.Region,
        Ruleset = mapping.Ruleset ?? current.Ruleset,
        Faction = mapping.Faction ?? current.Faction
    };

    public static CharacterDirectoryEntry Reduce(CharacterObserved observed, CharacterDirectoryEntry? current, EventContext context)
    {
        if (current is null)
        {
            var id = new CharacterId(Guid.Parse(context.EventSourceId.Value));
            return new(id, observed.WorkspaceId, observed.Name, observed.Class, observed.Race, observed.Level, observed.Faction,
                observed.Region, observed.Ruleset, observed.ObservedAt, observed.IsDemo);
        }

        return observed.ObservedAt < current.LastObservedAt ? current : current with
        {
            Name = observed.Name,
            Class = observed.Class,
            Race = observed.Race,
            Level = observed.Level,
            Faction = string.IsNullOrWhiteSpace(observed.Faction) || observed.Faction == "Unknown" ? current.Faction : observed.Faction,
            Region = observed.Region == GameRegion.Unknown ? current.Region : observed.Region,
            Ruleset = observed.Ruleset == GameRuleset.Unknown ? current.Ruleset : observed.Ruleset,
            LastObservedAt = observed.ObservedAt
        };
    }

    public static CharacterDirectoryEntry? Reduce(InventorySectionObserved observed, CharacterDirectoryEntry? current)
    {
        if (current is null || observed.Container is not (InventoryContainer.Bags or InventoryContainer.Bank)) return current;
        var isBags = observed.Container == InventoryContainer.Bags;
        var sources = current.CandidateSources();
        var before = isBags ? sources.Bags : sources.Bank;
        var after = SourceCandidates.Observe(
            before, new DirectorySectionSource(observed.Source, observed.Completeness, observed.ObservedAt), Source, Replaces);
        return ReferenceEquals(before, after)
            ? current
            : current.WithSources(isBags ? sources with { Bags = after } : sources with { Bank = after });
    }

    public static CharacterDirectoryEntry? Reduce(CurrencyObserved observed, CharacterDirectoryEntry? current)
    {
        if (current is null) return null;
        var sources = current.CandidateSources();
        var gold = SourceCandidates.Observe(
            sources.Gold, new DirectorySectionSource(observed.Source, observed.Completeness, observed.ObservedAt, observed.Copper?.Value), Source, Replaces);
        return ReferenceEquals(gold, sources.Gold) ? current : current.WithSources(sources with { Gold = gold });
    }

    /// <summary>A pin changes which retained observation the row shows, as it does on the character itself (ADR 0151).</summary>
    public static CharacterDirectoryEntry? Reduce(SectionSourcePreferenceSet set, CharacterDirectoryEntry? current)
    {
        if (current is null) return null;
        var pinned = string.IsNullOrWhiteSpace(set.Source) ? null : set.Source;
        var sources = current.CandidateSources();
        return set.Section switch
        {
            SourcedSection.Gold => current.WithSources(sources with { PinnedGold = pinned }),
            SourcedSection.Bags => current.WithSources(sources with { PinnedBags = pinned }),
            SourcedSection.Bank => current.WithSources(sources with { PinnedBank = pinned }),
            _ => current
        };
    }

    // A row that has one source per section and no pin stores nothing extra: its columns are the candidates.
    DirectorySectionSources CandidateSources() => DirectorySectionSources.Read(SectionSources) ?? new(
        Seed(CurrencySource, CurrencyCompleteness, CurrencyObservedAt, CurrencyCopper),
        Seed(BagsSource, BagsCompleteness, BagsObservedAt),
        Seed(BankSource, BankCompleteness, BankObservedAt));

    CharacterDirectoryEntry WithSources(DirectorySectionSources sources)
    {
        var gold = SourceCandidates.Effective(sources.Gold, sources.PinnedGold, Source,
            source => source is { Completeness: not SectionCompleteness.Unknown, Copper: not null });
        var bags = SourceCandidates.Effective(sources.Bags, sources.PinnedBags, Source, IsKnown);
        var bank = SourceCandidates.Effective(sources.Bank, sources.PinnedBank, Source, IsKnown);
        return this with
        {
            SectionSources = sources.Write(),
            CurrencyCompleteness = gold?.Completeness ?? SectionCompleteness.Unknown,
            CurrencyCopper = gold?.Copper is { } copper ? new Copper(copper) : null,
            CurrencyObservedAt = gold?.ObservedAt,
            CurrencySource = gold?.Source,
            BagsCompleteness = bags?.Completeness ?? SectionCompleteness.Unknown,
            BagsObservedAt = bags?.ObservedAt,
            BagsSource = bags?.Source,
            BankCompleteness = bank?.Completeness ?? SectionCompleteness.Unknown,
            BankObservedAt = bank?.ObservedAt,
            BankSource = bank?.Source
        };
    }

    static DirectorySectionSource[] Seed(string? source, SectionCompleteness completeness, DateTimeOffset? observedAt, Copper? copper = null) =>
        completeness == SectionCompleteness.Unknown && observedAt is null && source is null ? [] : [new(source, completeness, observedAt, copper?.Value)];

    static string? Source(DirectorySectionSource source) => source.Source;

    static bool IsKnown(DirectorySectionSource source) => source.Completeness != SectionCompleteness.Unknown;

    // A section that was never observed is unknown and undated, as the row's columns say.
    static bool Replaces(DirectorySectionSource? current, DirectorySectionSource incoming) =>
        SectionProvenanceMerge.ShouldReplace(current?.Completeness ?? SectionCompleteness.Unknown, current?.ObservedAt, current?.Source,
            incoming.Completeness, incoming.ObservedAt, incoming.Source);
}

/// <summary>What one source last said about a section of a directory row: when, how completely and, for gold, how much.</summary>
public record DirectorySectionSource(string? Source, SectionCompleteness Completeness, DateTimeOffset? ObservedAt, long? Copper = null);

/// <summary>
/// The directory's copy of what each source last said and of the pins (ADR 0151), the merge rule's choice first.
/// It is kept as text in one column so the row stays a flat table row.
/// </summary>
public record DirectorySectionSources(
    DirectorySectionSource[] Gold,
    DirectorySectionSource[] Bags,
    DirectorySectionSource[] Bank,
    string? PinnedGold = null,
    string? PinnedBags = null,
    string? PinnedBank = null)
{
    internal static DirectorySectionSources? Read(string? text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        try
        {
            return JsonSerializer.Deserialize<DirectorySectionSources>(text) is { Gold: not null, Bags: not null, Bank: not null } sources ? sources : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal string? Write() =>
        Gold.Length <= 1 && Bags.Length <= 1 && Bank.Length <= 1 && PinnedGold is null && PinnedBags is null && PinnedBank is null
            ? null
            : JsonSerializer.Serialize(this);
}

public class CharacterDirectoryEntryMap : IEntityTypeConfiguration<CharacterDirectoryEntry>
{
    public void Configure(EntityTypeBuilder<CharacterDirectoryEntry> table) => table.ToTable("CharacterDirectoryEntries");
}
