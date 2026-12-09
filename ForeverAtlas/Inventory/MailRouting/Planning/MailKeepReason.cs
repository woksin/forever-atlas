namespace ForeverAtlas.Inventory.MailRouting.Planning;

/// <summary>
/// Which of the three keep amounts decided what a source holds back. The largest wins; on a tie the rule is named
/// before the reserve, and the reserve before the restock target. Append new reasons at the end.
/// </summary>
public enum MailKeepReason
{
    /// <summary>Nothing is kept.</summary>
    None = 0,

    /// <summary>The amount the routing rule keeps on each source.</summary>
    Rule = 1,

    /// <summary>The workspace item reserve.</summary>
    Reserve = 2,

    /// <summary>The source character's restock target for the item.</summary>
    RestockTarget = 3
}
