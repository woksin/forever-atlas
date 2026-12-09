using System.ComponentModel.DataAnnotations.Schema;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster.Roles;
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
    DateTimeOffset? RetiredAt = null,
    DateTimeOffset? ArchivedAt = null,
    bool IsLinkedAlias = false)
{
    /// <summary>Overlay from the character document on live roster reads, not a directory table column.</summary>
    [NotMapped]
    public CharacterRole[]? Roles { get; init; }

    public static ISubject<IEnumerable<CharacterDirectoryEntry>> CharactersInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        PinnedSections.Observe(workspaceId, rm).AsLiveQuery();

    public static CharacterDirectoryEntry? Reduce(WorkspaceItemRemoved removed, CharacterDirectoryEntry? current) => null;
    public static CharacterDirectoryEntry? Reduce(CharacterRemovedWithWorkspace removed, CharacterDirectoryEntry? current) => null;

    // Archived, or linked into another entry (ADR 0160). RetiredAt is set while either holds: the entry is off the
    // roster, Today and totals, and nothing observed for it is dropped.
    public static CharacterDirectoryEntry? Reduce(CharacterArchived archived, CharacterDirectoryEntry? current, EventContext context) =>
        current is null ? null : current with { ArchivedAt = context.Occurred, RetiredAt = current.RetiredAt ?? context.Occurred };

    public static CharacterDirectoryEntry? Reduce(CharacterRestored restored, CharacterDirectoryEntry? current) =>
        current is null ? null : current with { ArchivedAt = null, RetiredAt = current.IsLinkedAlias ? current.RetiredAt : null };

    public static CharacterDirectoryEntry? Reduce(CharacterIdentityAbsorbed absorbed, CharacterDirectoryEntry? current, EventContext context) =>
        current is null ? null : current with { IsLinkedAlias = true, RetiredAt = current.RetiredAt ?? context.Occurred };

    public static CharacterDirectoryEntry? Reduce(CharacterIdentityReleased released, CharacterDirectoryEntry? current) =>
        current is null ? null : current with { IsLinkedAlias = false, RetiredAt = current.ArchivedAt };

    public static CharacterDirectoryEntry? Reduce(CharacterContextSet mapping, CharacterDirectoryEntry? current) => current is null ? null : current with
    {
        Region = current.Region == GameRegion.Unknown ? mapping.Region ?? current.Region : current.Region,
        Ruleset = current.Ruleset == GameRuleset.Unknown ? mapping.Ruleset ?? current.Ruleset : current.Ruleset,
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
            Ruleset = current.Ruleset == GameRuleset.Unknown ? observed.Ruleset : current.Ruleset,
            LastObservedAt = observed.ObservedAt
        };
    }

    public static CharacterDirectoryEntry? Reduce(InventorySectionObserved observed, CharacterDirectoryEntry? current) =>
        current is null ? null : observed.Container switch
        {
            InventoryContainer.Bags when SectionProvenanceMerge.ShouldReplace(current.BagsCompleteness, current.BagsObservedAt,
                current.BagsSource, observed.Completeness, observed.ObservedAt, observed.Source) => current with
                { BagsCompleteness = observed.Completeness, BagsObservedAt = observed.ObservedAt, BagsSource = observed.Source },
            InventoryContainer.Bank when SectionProvenanceMerge.ShouldReplace(current.BankCompleteness, current.BankObservedAt,
                current.BankSource, observed.Completeness, observed.ObservedAt, observed.Source) => current with
                { BankCompleteness = observed.Completeness, BankObservedAt = observed.ObservedAt, BankSource = observed.Source },
            _ => current
        };

    public static CharacterDirectoryEntry? Reduce(CurrencyObserved observed, CharacterDirectoryEntry? current) =>
        current is not null && SectionProvenanceMerge.ShouldReplace(current.CurrencyCompleteness, current.CurrencyObservedAt,
            current.CurrencySource, observed.Completeness, observed.ObservedAt, observed.Source)
            ? current with
            {
                CurrencyCompleteness = observed.Completeness,
                CurrencyCopper = observed.Copper,
                CurrencyObservedAt = observed.ObservedAt,
                CurrencySource = observed.Source
            }
            : current;
}

public class CharacterDirectoryEntryMap : IEntityTypeConfiguration<CharacterDirectoryEntry>
{
    public void Configure(EntityTypeBuilder<CharacterDirectoryEntry> table) => table.ToTable("CharacterDirectoryEntries");
}
