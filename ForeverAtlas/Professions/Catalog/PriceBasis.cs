namespace ForeverAtlas.Professions.Catalog;

/// <summary>
/// Where a unit price comes from. The values travel to the screens as evidence labels.
/// </summary>
public static class PriceBasis
{
    public const string Vendor = "vendor";
    public const string Auction = "auction";
    public const string OwnedFloor = "owned-vendor-floor";
    public const string Craft = "craft";
    public const string Unknown = "unknown";
}
