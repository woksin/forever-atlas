using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Collections.Catalog.Coverage;
using ForeverAtlas.Collections.Tracking.Progress;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Collections.Tracking.Score;

/// <summary>
/// One weighted completion percentage over the collection categories the player tracks, from the player's own
/// observations. Only categories with an observed catalog total are counted; the rest are listed as not observed,
/// never as 0%. The weights arrive as a query argument (<c>kind:weight,kind:weight</c>); empty means every category, weight 1.
/// </summary>
[ReadModel]
public record CollectionScore(bool IsDemo, double? Percent, int TotalWeight, CategoryScore[] Categories)
{
    public static ISubject<IEnumerable<CollectionScore>> CollectionScoreInWorkspace(
        WorkspaceId workspaceId, string weights, IReadModels models, ICollectibleCatalogProvider catalog)
    {
        var parsed = CollectionScoreCalculation.ParseWeights(weights);
        return CollectionProgress.CollectionProgressInWorkspace(workspaceId, models, catalog)
            .Select(rows => (IEnumerable<CollectionScore>)[CollectionScoreCalculation.ForRows(rows, parsed)])
            .AsLiveQuery();
    }
}

/// <summary>One category of the score. <c>State</c> is counted, notObserved or notTracked.</summary>
public record CategoryScore(string Kind, string State, int Weight, int? Collected, int? Total, double? Percent, double? Contribution);

public record CategoryCompletion(string Kind, int? Collected, int? Total);

public static class CollectionScoreCalculation
{
    public const string Counted = "counted";
    public const string NotObserved = "notObserved";
    public const string NotTracked = "notTracked";
    public const int MaxWeight = 100;

    public static readonly string[] Kinds = ["mounts", "companions", "toys", "titles", "reputations"];

    public static IReadOnlyDictionary<string, int> ParseWeights(string? weights)
    {
        var result = new Dictionary<string, int>();
        foreach (var part in (weights ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var pair = part.Split(':', 2);
            if (pair.Length == 2 && Kinds.Contains(pair[0]) &&
                int.TryParse(pair[1], NumberStyles.None, CultureInfo.InvariantCulture, out var weight) && weight <= MaxWeight)
                result[pair[0]] = weight;
        }

        return result;
    }

    public static CollectionScore ForRows(IEnumerable<CollectionProgress> rows, IReadOnlyDictionary<string, int> weights)
    {
        var characters = rows.Where(row => row.CharacterId is not null).ToArray();
        return Calculate(Kinds.Select(kind => Aggregate(kind, characters)), weights, characters.Any(row => row.IsDemo));
    }

    /// <summary>A collectible counts as collected when any character observed it, so the missing ones are those missing everywhere.</summary>
    static CategoryCompletion Aggregate(string kind, CollectionProgress[] characters)
    {
        var sections = characters.Select(row => row.Sections.FirstOrDefault(section => section.Kind == kind))
            .Where(section => section is { CatalogCount: > 0 }).Select(section => section!).ToArray();
        if (sections.Length == 0) return new(kind, null, null);
        var missing = sections.Select(section => section.NotObserved.AsEnumerable()).Aggregate((left, right) => left.Intersect(right)).Count();
        var total = sections.Max(section => section.CatalogCount!.Value);
        return new(kind, Math.Max(0, total - missing), total);
    }

    /// <summary>Weighted mean of the counted categories' completion. A kind missing from <paramref name="weights"/> has weight 1.</summary>
    public static CollectionScore Calculate(IEnumerable<CategoryCompletion> categories, IReadOnlyDictionary<string, int> weights, bool isDemo = false)
    {
        var entries = categories.Select(category => (Category: category, Weight: weights.GetValueOrDefault(category.Kind, 1))).ToArray();
        var counted = entries.Where(entry => entry.Weight > 0 && entry.Category.Total is > 0 && entry.Category.Collected is not null).ToArray();
        var totalWeight = counted.Sum(entry => entry.Weight);
        var scores = entries.Select(entry =>
        {
            var (category, weight) = entry;
            if (weight <= 0) return new CategoryScore(category.Kind, NotTracked, 0, category.Collected, category.Total, null, null);
            if (!counted.Contains(entry)) return new CategoryScore(category.Kind, NotObserved, weight, null, null, null, null);
            var percent = 100d * category.Collected!.Value / category.Total!.Value;
            return new CategoryScore(category.Kind, Counted, weight, category.Collected, category.Total, Round(percent), Round(percent * weight / totalWeight));
        }).ToArray();
        return new(isDemo, totalWeight == 0 ? null : Round(counted.Sum(entry => 100d * entry.Category.Collected!.Value / entry.Category.Total!.Value * entry.Weight) / totalWeight),
            totalWeight, scores);
    }

    static double Round(double value) => Math.Round(value, 1, MidpointRounding.AwayFromZero);
}
