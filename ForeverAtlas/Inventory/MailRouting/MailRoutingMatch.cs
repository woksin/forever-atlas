namespace ForeverAtlas.Inventory.MailRouting;

/// <summary>
/// What a routing rule matches. Append new kinds at the end: stored events keep the numbers.
/// </summary>
public enum MailRoutingMatch
{
    /// <summary>One item ID.</summary>
    Item = 0,

    /// <summary>A list of item IDs the player entered.</summary>
    ItemList = 1,

    /// <summary>The reagents of a saved production plan, as its current snapshot lists them.</summary>
    SavedPlanInputs = 2
}
