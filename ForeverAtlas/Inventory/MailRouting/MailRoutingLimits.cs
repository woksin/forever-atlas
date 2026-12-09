namespace ForeverAtlas.Inventory.MailRouting;

static class MailRoutingLimits
{
    internal const int MaxNameLength = 120;
    internal const int MaxItemsPerRule = 200;
    internal const int MaxKeepOnSource = 1_000_000;
    internal const int MaxPriority = 1000;

    /// <summary>The mail plan evaluates every rule on each change, so a workspace holds a bounded number of them.</summary>
    internal const int MaxRulesPerWorkspace = 500;
}
