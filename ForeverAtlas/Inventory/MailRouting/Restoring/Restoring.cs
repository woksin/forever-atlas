using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Inventory.MailRouting.Restoring;

/// <summary>
/// The player undid removing a routing rule (ADR 0202). It carries the rule as entered and the time it was first
/// added, so the rule keeps its place among rules of the same priority. Only the undo of a recent change appends this.
/// </summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("mail-routing-rule-restored")]
public record MailRoutingRuleRestored(
    WorkspaceId WorkspaceId,
    string Name,
    MailRoutingMatch Match,
    int[] ItemIds,
    PlanId? PlanId,
    CharacterId DestinationId,
    int KeepOnSource,
    int Priority,
    DateTimeOffset DefinedAt);
