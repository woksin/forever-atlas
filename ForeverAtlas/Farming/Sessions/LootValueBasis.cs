namespace ForeverAtlas.Farming.Sessions;

/// <summary>
/// What an unsold loot estimate rests on. Unknown means no price exists, which is not the same as worthless.
/// </summary>
public enum LootValueBasis
{
    Unknown = 0,
    ReferenceEstimate = 1,
    VendorPrice = 2
}
