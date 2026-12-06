using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.ChangeFeed;

/// <summary>The bounded, read-only digest for a single opening of the Market page.</summary>
[ReadModel]
public record MarketChangeDigest(MarketChange[] Rows, DateTimeOffset? From, bool IsFixture, bool IsLimited, bool IsUnavailable)
{
    public static Task<MarketChangeDigest> ChangesSinceMarketOpened(WorkspaceId workspaceId, MarketKey marketKey,
        string previousOpen, string currentOpen, MarketChangeReader reader, IHttpContextAccessor requests, CancellationToken cancellationToken) =>
        reader.Read(new(workspaceId, marketKey, previousOpen, currentOpen), requests.HttpContext, cancellationToken);
}

public record MarketChange(string Kind, int? ItemId, string Source, DateTimeOffset ChangedAt,
    MarketChangeObservation Before, MarketChangeObservation After)
{
    public ObservedAskRange? Range { get; init; }
    public string? ResetReferenceCopper { get; init; }
    public int? StaleAfterHours { get; init; }
}

/// <summary>Whole copper and unit counts travel as strings so the browser can show exact values.</summary>
public record MarketChangeObservation(DateTimeOffset ObservedAt, string? Value, string? SnapshotId);

public record ObservedAskRange(string LowCopper, string HighCopper, int Samples, DateTimeOffset FirstObservedAt);

internal sealed record MarketOpening(WorkspaceId Workspace, MarketKey Market, string PreviousOpen, string CurrentOpen);
