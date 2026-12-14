using System.Text.Json.Serialization;

namespace ForeverAtlas.Accounts.Import;

/// <summary>A bounded log of confirmed own posts, not a complete inventory of auctions.</summary>
public record ExportedAuctionPosts(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    ObservedAuctionPost[]? Posts)
{
    public const int MaximumPosts = 200;

    internal bool IsValid() => Completeness == SectionCompleteness.Partial && ObservedAt > DateTimeOffset.UnixEpoch &&
        (Posts is null || (Posts.Length <= MaximumPosts && Posts.All(post => post is not null && post.IsValid() && post.PostedAt <= ObservedAt)));
}

/// <summary>The bid, buyout and deposit describe this post's quantity. The competing ask is per unit.</summary>
public record ObservedAuctionPost
{
    const long MaximumCopper = 9007199254740991;

    public required int ItemId { get; init; }
    public required int Quantity { get; init; }
    public required int DurationHours { get; init; }
    public Copper? StartCopper { get; init; }
    public Copper? BuyoutCopper { get; init; }
    public Copper? DepositCopper { get; init; }
    public required DateTimeOffset PostedAt { get; init; }
    public Copper? LowestAskCopper { get; init; }

    internal bool IsValid() => ItemId > 0 && Quantity > 0 && DurationHours is 2 or 8 or 12 or 24 or 48 &&
        PostedAt > DateTimeOffset.UnixEpoch && HasValidPrices();

    bool HasValidPrices() => (StartCopper is not null || BuyoutCopper is not null) && ValidPrice(StartCopper) &&
        ValidPrice(BuyoutCopper) && ValidPrice(LowestAskCopper) && DepositCopper is null or { Value: >= 0 and <= MaximumCopper };

    static bool ValidPrice(Copper? price) => price is null or { Value: > 0 and <= MaximumCopper };
}
