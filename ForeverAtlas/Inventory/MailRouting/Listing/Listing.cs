using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.MailRouting.Removing;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.MailRouting.Listing;

/// <summary>
/// One routing rule as the player entered it. A rule is replaced by removing it and adding another.
/// </summary>
[ReadModel]
public record MailRoutingRule(
    MailRoutingRuleId Id,
    WorkspaceId WorkspaceId,
    string Name,
    MailRoutingMatch Match,
    int[] ItemIds,
    PlanId? PlanId,
    CharacterId DestinationId,
    int KeepOnSource,
    int Priority,
    DateTimeOffset DefinedAt)
{
    public static ISubject<IEnumerable<MailRoutingRule>> MailRoutingRulesInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<MailRoutingRule>(rule => rule.WorkspaceId == workspaceId);

    public static MailRoutingRule Reduce(MailRoutingRuleDefined defined, MailRoutingRule? current, EventContext context) =>
        current ?? new(new MailRoutingRuleId(Guid.Parse(context.EventSourceId.Value)), defined.WorkspaceId, defined.Name, defined.Match,
            defined.ItemIds, defined.PlanId, defined.DestinationId, defined.KeepOnSource, defined.Priority, context.Occurred);

    public static MailRoutingRule? Reduce(MailRoutingRuleRemoved removed, MailRoutingRule? current) => null;

    public static MailRoutingRule? Reduce(WorkspaceItemRemoved removed, MailRoutingRule? current) => null;
}
