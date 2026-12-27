namespace ForeverAtlas.Groups.SupplyDrives;

/// <summary>The identity of one supply drive. The client chooses it, so a retry starts the drive only once.</summary>
/// <param name="Value">The identity.</param>
public record SupplyDriveId(Guid Value) : ConceptAs<Guid>(Value)
{
    public static readonly SupplyDriveId NotSet = new(Guid.Empty);
}

/// <summary>The identity of one line on a supply drive.</summary>
/// <param name="Value">The identity.</param>
public record SupplyNeedId(Guid Value) : ConceptAs<Guid>(Value)
{
    public static readonly SupplyNeedId NotSet = new(Guid.Empty);
}

/// <summary>The identity of one promise or hand-in. A used id is never counted again, also after it was withdrawn or voided.</summary>
/// <param name="Value">The identity.</param>
public record SupplyEntryId(Guid Value) : ConceptAs<Guid>(Value)
{
    public static readonly SupplyEntryId NotSet = new(Guid.Empty);
}
