using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.StockAge.Reviewing;

/// <summary>The current spans of comparable stock counts on one character stream, derived from existing imports.</summary>
[ReadModel]
public record StockAgeHistory(CharacterId Id, WorkspaceId WorkspaceId, StockAgeSection[] Sections)
{
    const int SourcesPerContainer = 16;

    public static StockAgeHistory Reduce(CharacterObserved observed, StockAgeHistory? current, EventContext context) =>
        current ?? new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, []);

    public static StockAgeHistory? Reduce(WorkspaceItemRemoved removed, StockAgeHistory? current) => null;

    public static StockAgeHistory? Reduce(InventorySectionObserved observed, StockAgeHistory? current)
    {
        if (current is null || observed.Container is not (InventoryContainer.Bags or InventoryContainer.Bank) ||
            observed.ObservedAt is not { } at || string.IsNullOrWhiteSpace(observed.Source) ||
            observed.Source == SourceName.Unknown.Value || observed.Completeness == SectionCompleteness.Unknown) return current;

        var source = observed.Source;
        var prior = current.Sections.SingleOrDefault(section => section.Container == observed.Container && section.Source == source);
        var next = StockAgeSection.Track(prior, observed, source, at);
        if (ReferenceEquals(prior, next)) return current;
        var retained = current.Sections.Where(section => section.Container == observed.Container && section != prior)
            .Append(next).OrderByDescending(section => section.At).Take(SourcesPerContainer);
        return current with { Sections = [.. current.Sections.Where(section => section.Container != observed.Container), .. retained] };
    }
}

public record StockAgeSection(InventoryContainer Container, string Source, DateTimeOffset At, bool Complete, StockCountSpan[] Counts)
{
    internal static StockAgeSection Track(StockAgeSection? prior, InventorySectionObserved observed, string source, DateTimeOffset at)
    {
        var complete = observed.Completeness == SectionCompleteness.Complete;
        if (prior is not null && at == prior.At && !complete) return prior;

        var counts = complete ? observed.Items.Where(item => item.ItemId > 0 && item.Quantity > 0).GroupBy(item => item.ItemId)
            .ToDictionary(group => group.Key, group => group.Sum(item => (long)item.Quantity)) : new Dictionary<int, long>();
        if (prior is not null && (at < prior.At || (at == prior.At && prior.Complete)))
        {
            // A late, contradictory observation can shorten a span, but never extend it backwards.
            var corrected = prior.Counts.Select(count => count.Since is { } since && at >= since &&
                (!complete || counts.GetValueOrDefault(count.ItemId) != count.Quantity)
                    ? count with { Since = at == prior.At ? null : prior.At } : count).ToArray();
            return corrected.SequenceEqual(prior.Counts) ? prior : prior with { Counts = corrected };
        }

        var previous = prior?.Counts.ToDictionary(row => row.ItemId);
        return new(observed.Container, source, at, complete, [.. counts.Select(pair =>
            previous?.GetValueOrDefault(pair.Key) is { Since: not null } existing && existing.Quantity == pair.Value
                ? existing : new StockCountSpan(pair.Key, pair.Value, at))]);
    }
}

public record StockCountSpan(int ItemId, long Quantity, DateTimeOffset? Since);
