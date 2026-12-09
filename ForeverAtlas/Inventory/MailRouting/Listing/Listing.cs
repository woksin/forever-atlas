using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.MailRouting.Removing;
using ForeverAtlas.Inventory.MailRouting.Restoring;
using ForeverAtlas.Inventory.MailRouting.Updating;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.MailRouting.Listing;

/// <summary>
/// One routing rule as the player last entered it. Editing keeps the identity and <see cref="DefinedAt"/>, which orders
/// rules of the same priority.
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

    public static async Task<MailRoutingRule?> MailRoutingRuleByIdInWorkspace(MailRoutingRuleId id, WorkspaceId workspaceId, IReadModels rm) =>
        await rm.GetInstanceById<MailRoutingRule>(id.Value) is { } rule && rule.WorkspaceId == workspaceId ? rule : null;

    public static MailRoutingRule Reduce(MailRoutingRuleDefined defined, MailRoutingRule? current, EventContext context) =>
        current ?? new(new MailRoutingRuleId(Guid.Parse(context.EventSourceId.Value)), defined.WorkspaceId, defined.Name, defined.Match,
            defined.ItemIds, defined.PlanId, defined.DestinationId, defined.KeepOnSource, defined.Priority, context.Occurred);

    public static MailRoutingRule? Reduce(MailRoutingRuleUpdated updated, MailRoutingRule? current) => current is null ? null : current with
    {
        Name = updated.Name,
        Match = updated.Match,
        ItemIds = updated.ItemIds,
        PlanId = updated.PlanId,
        DestinationId = updated.DestinationId,
        KeepOnSource = updated.KeepOnSource,
        Priority = updated.Priority
    };

    public static MailRoutingRule? Reduce(MailRoutingRuleRemoved removed, MailRoutingRule? current) => null;

    // Undo of a removal (ADR 0202): the rule is back as entered, with the time it was first added.
    public static MailRoutingRule Reduce(MailRoutingRuleRestored restored, MailRoutingRule? current, EventContext context) =>
        current ?? new(new MailRoutingRuleId(Guid.Parse(context.EventSourceId.Value)), restored.WorkspaceId, restored.Name, restored.Match,
            restored.ItemIds, restored.PlanId, restored.DestinationId, restored.KeepOnSource, restored.Priority, restored.DefinedAt);

    public static MailRoutingRule? Reduce(WorkspaceItemRemoved removed, MailRoutingRule? current) => null;
    public static MailRoutingRule? Reduce(MailRoutingRuleRemovedWithWorkspace removed, MailRoutingRule? current) => null;
}
