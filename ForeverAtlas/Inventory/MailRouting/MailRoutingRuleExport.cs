using ForeverAtlas.Inventory.MailRouting.Listing;

namespace ForeverAtlas.Inventory.MailRouting;

/// <summary>
/// A mail routing rule as the player entered it, for the workspace export. Character and plan ids are workspace
/// identities. The mail plan is not exported: it is derived again from the rules and the observed inventory.
/// </summary>
public record MailRoutingRuleExport(
    Guid Id,
    string Name,
    MailRoutingMatch Match,
    int[] ItemIds,
    Guid? PlanId,
    Guid DestinationId,
    int KeepOnSource,
    int Priority,
    DateTimeOffset DefinedAt)
{
    internal static MailRoutingRuleExport From(MailRoutingRule rule) => new(
        rule.Id.Value, rule.Name, rule.Match, rule.ItemIds, rule.PlanId?.Value, rule.DestinationId.Value,
        rule.KeepOnSource, rule.Priority, rule.DefinedAt);
}
