using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Auctions.ListingReview;

/// <summary>Confirmed posts on the character stream, independent of snapshots of currently listed auctions.</summary>
[ReadModel]
public record ConfirmedAuctionPosts(CharacterId Id, WorkspaceId WorkspaceId, CharacterName Character, ObservedAuctionPost[] Posts)
{
    public static ConfirmedAuctionPosts? Reduce(WorkspaceItemRemoved removed, ConfirmedAuctionPosts? current) => null;
    public static ConfirmedAuctionPosts? Reduce(CharacterRemovedWithWorkspace removed, ConfirmedAuctionPosts? current) => null;

    public static ConfirmedAuctionPosts Reduce(CharacterObserved observed, ConfirmedAuctionPosts? current, EventContext context) =>
        current is null
            ? new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.Name, [])
            : current with { Character = observed.Name };

    public static ConfirmedAuctionPosts? Reduce(AuctionPostsObserved observed, ConfirmedAuctionPosts? current) =>
        current is null ? null : current with
        {
            Posts = [.. ListingOutcomeMath.DistinctPosts(current.Id, current.Posts.Concat(observed.Posts), observed.ObservedAt)]
        };
}
