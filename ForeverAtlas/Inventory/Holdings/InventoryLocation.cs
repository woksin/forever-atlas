namespace ForeverAtlas.Inventory.Holdings;

/// <summary>
/// The places a holding can be observed in. Bags and bank are stock a character can use now. Mail still has to be
/// collected, so it is available only to its own character by policy; an auction listing is held by the auction house
/// and is never available (ADR 0027).
/// </summary>
public static class InventoryLocation
{
    public const string Bags = "bags";
    public const string Bank = "bank";
    public const string Mail = "mail";
    public const string Equipped = "equipped";
    public const string AuctionListing = "auction";
}
