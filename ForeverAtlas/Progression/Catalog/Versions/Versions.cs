namespace ForeverAtlas.Progression.Catalog.Versions;

/// <summary>
/// The catalog version progression screens read from, with measured coverage. There is one built-in fixture version for now.
/// </summary>
[ReadModel]
public record CatalogStatus(
    CatalogVersion Version,
    int Items,
    int ItemsWithoutSource,
    int AcquisitionSources,
    int Quests,
    int Content,
    int Factions,
    int TrainingEntries,
    int LowestQuestLevel,
    int HighestQuestLevel,
    IEnumerable<StatKey> Stats,
    IEnumerable<WeightSetDefinition> WeightSets,
    IEnumerable<string> NotModeled)
{
    public static CatalogStatus ActiveCatalog() => new(
        FixtureCatalog.Version,
        FixtureCatalog.Items.Count,
        FixtureCatalog.Items.Count(item => !FixtureCatalog.SourcesFor(item.Key.Value).Any()),
        FixtureCatalog.Sources.Count,
        FixtureCatalog.Quests.Count,
        FixtureCatalog.Content.Count,
        FixtureCatalog.Factions.Count,
        FixtureCatalog.Training.Count,
        FixtureCatalog.Quests.Min(quest => quest.MinLevel),
        FixtureCatalog.Quests.Max(quest => quest.MinLevel),
        FixtureCatalog.Stats,
        FixtureCatalog.WeightSets,
        FixtureCatalog.NotModeled);
}
