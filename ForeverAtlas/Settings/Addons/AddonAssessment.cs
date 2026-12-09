using ForeverAtlas.Settings.Addons.Report;

namespace ForeverAtlas.Settings.Addons;

/// <summary>
/// An installed addon as shown by the compatibility center.
/// </summary>
public record InstalledAddon(
    string Folder,
    string? Title,
    string? Version,
    string? Author,
    IEnumerable<int> Interfaces,
    InterfaceMatch InterfaceMatch,
    IEnumerable<string> SavedVariables,
    IEnumerable<ReportedSavedVariablesFile> Files,
    KnownAddon? Known,
    IEnumerable<string>? RequiredDependencies = null,
    IEnumerable<string>? OptionalDependencies = null,
    DateTimeOffset? NewestFileAt = null);

/// <summary>
/// Judges a sanitized addon report against the target Interface number and the known-addon catalog.
/// </summary>
public static class AddonAssessment
{
    const int MaximumListed = 5;

    public static InterfaceMatch MatchInterface(IEnumerable<int> declared, int target)
    {
        var interfaces = declared.ToArray();
        return interfaces.Length == 0 ? InterfaceMatch.Undeclared : interfaces.Contains(target) ? InterfaceMatch.Matches : InterfaceMatch.Different;
    }

    public static IReadOnlyList<InstalledAddon> Describe(AddonInventoryReport report, int target) => report.Addons
        .Select(addon => new InstalledAddon(addon.Folder, addon.Title, addon.Version, addon.Author, addon.Interfaces,
            MatchInterface(addon.Interfaces, target), addon.SavedVariables.Concat(addon.SavedVariablesPerCharacter).ToArray(),
            addon.Files, AddonCatalog.Find(addon.Folder), addon.RequiredDependencies, addon.OptionalDependencies, addon.NewestFileAt))
        .ToArray();

    public static IReadOnlyList<string> Recommend(IReadOnlyList<InstalledAddon> addons, int target)
    {
        var recommendations = new List<string>();
        foreach (var addon in addons.Where(addon => addon.Known is { Adapter: AdapterStatus.Supported } && addon.Folder != "ForeverAtlas"))
            recommendations.Add(RecommendImport(addon));

        foreach (var group in addons.Where(addon => addon.Known?.OverlapGroup is not null).GroupBy(addon => addon.Known!.OverlapGroup!))
        {
            var names = group.Select(addon => addon.Known!.Name).Distinct().Take(MaximumListed + 1).ToArray();
            if (names.Length > 1)
                recommendations.Add($"Several addons record the same {group.Key} data ({string.Join(", ", names.Take(MaximumListed))}). Atlas never adds their numbers together; pick one authoritative source per character.");
        }

        var planned = addons.Where(addon => addon.Known is { Adapter: AdapterStatus.Planned }).Select(addon => addon.Known!.Name).Distinct().ToArray();
        if (planned.Length > 0)
            recommendations.Add($"Adapters are planned but not built for: {string.Join(", ", planned.Take(MaximumListed))}{(planned.Length > MaximumListed ? " and others" : string.Empty)}. Atlas does not read them yet.");

        var different = addons.Where(addon => addon.InterfaceMatch == InterfaceMatch.Different).Select(addon => addon.Title ?? addon.Folder).Take(MaximumListed).ToArray();
        if (different.Length > 0)
            recommendations.Add($"These addons do not declare Interface {target}: {string.Join(", ", different)}. The game may mark them out of date; this is not a verified failure.");

        if (addons.All(addon => addon.Folder != "ForeverAtlas"))
            recommendations.Add("The Forever Atlas addon was not found in the scanned folder.");
        return recommendations;
    }

    static string RecommendImport(InstalledAddon addon)
    {
        var known = addon.Known!;
        var name = known.Name;
        if (!addon.Files.Any())
        {
            return $"{name} detected: import available once the game has written its SavedVariables. Log out of the game once.";
        }

        return known.ImportPath switch
        {
            AddonCatalog.GatherMateImportPath => $"{name} detected: import its base SavedVariables from Farming. Connector sync is not supported.",
            AddonCatalog.BagSyncImportPath => $"{name} detected: import its SavedVariables from Settings. Connector sync is not supported.",
            _ => $"{name} detected: import available. Import its SavedVariables from Settings or sync it with the connector."
        };
    }
}
