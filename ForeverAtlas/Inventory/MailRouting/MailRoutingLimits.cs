namespace ForeverAtlas.Inventory.MailRouting;

static class MailRoutingLimits
{
    internal const int MaxNameLength = 120;
    internal const int MaxItemsPerRule = 200;
    internal const int MaxKeepOnSource = 1_000_000;
    internal const int MaxPriority = 1000;
}
