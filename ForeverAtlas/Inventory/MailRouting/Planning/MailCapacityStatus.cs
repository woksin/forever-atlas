namespace ForeverAtlas.Inventory.MailRouting.Planning;

/// <summary>How the planned stacks compare with the destination's dated storage evidence.</summary>
public enum MailCapacityStatus
{
    Unknown = 0,
    FitsBags = 1,
    BagsShort = 2,
    NeedsBank = 3,
    StorageShort = 4
}
