using ForeverAtlas.Market.Watchlist.Groups;

namespace ForeverAtlas.Market.Watchlist;

/// <summary>Player-entered classification of one watched item in one market.</summary>
public record WatchlistOrganization(Guid[] GroupIds, string[] Tags)
{
    internal const int MaximumGroupsPerItem = 8;
    internal const int MaximumTagsPerItem = 8;
    internal const int MaximumTagLength = 32;
    internal static readonly WatchlistOrganization Empty = new([], []);

    internal bool IsEmpty => GroupIds.Length == 0 && Tags.Length == 0;

    internal bool IsValid => GroupIds is { Length: <= MaximumGroupsPerItem } && Array.TrueForAll(GroupIds, id => id != Guid.Empty) &&
        GroupIds.Distinct().Count() == GroupIds.Length && Tags is { Length: <= MaximumTagsPerItem } &&
        Array.TrueForAll(Tags, tag => WatchlistGroup.ValidName(tag, MaximumTagLength) && !tag.Contains(',')) &&
        Tags.Select(tag => tag.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Tags.Length;

    internal WatchlistOrganization Canonical() => new([.. GroupIds.Order()], [.. Tags.Select(tag => tag.Trim()).Order(StringComparer.OrdinalIgnoreCase)]);

    internal bool SameAs(WatchlistOrganization? other) => other is not null && GroupIds.SequenceEqual(other.GroupIds) && Tags.SequenceEqual(other.Tags);
}
