using ForeverAtlas.Progression.Catalog;

namespace ForeverAtlas.Progression.Raids.Journal;

/// <summary>
/// The dungeons and raids of the active catalog. Release state is only "confirmed" when the catalog row carries a source link.
/// </summary>
[ReadModel]
public record ContentJournal(IEnumerable<ContentJournalEntry> Entries, CatalogVersion Catalog)
{
    public static ContentJournal CatalogContent() => new(
        [
            .. FixtureCatalog.Content.Select(content => new ContentJournalEntry(
                content.Key,
                content.Name,
                content.Type,
                content.MinLevel,
                content.Attunement,
                content.Attunement is { } attunement ? FixtureCatalog.Attunement(attunement.Value)?.Name : null,
                content.Reset,
                content.ReleaseConfirmed && !string.IsNullOrWhiteSpace(content.ReleaseSourceUrl),
                content.ReleaseSourceUrl,
                content.Bosses ?? [],
                [.. FixtureCatalog.PrepTemplates.Where(item => item.Content == content.Key)],
                content.Provenance))
        ],
        FixtureCatalog.Version);
}

public record ContentJournalEntry(
    ContentKey Key,
    string Name,
    ContentType Type,
    int? MinLevel,
    AttunementKey? Attunement,
    string? AttunementName,
    ResetRule Reset,
    bool ReleaseConfirmed,
    string? ReleaseSourceUrl,
    IEnumerable<string> Bosses,
    IEnumerable<PrepTemplateItem> Prep,
    CatalogProvenance Provenance);
