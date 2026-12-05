namespace ForeverAtlas.Inventory.Holdings;

/// <summary>
/// The places a holding can be observed in. Only bags and bank are stock a character can use now: mail
/// still has to be collected and an auction listing is held by the auction house, so neither is available.
/// </summary>
public static class InventoryLocation
{
    public const string Bags = "bags";
    public const string Bank = "bank";
    public const string Mail = "mail";
    public const string Equipped = "equipped";
    public const string AuctionListing = "auction";
}
