using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Workshop.Production;

namespace ForeverAtlas.Goals.Tree.Overview;

/// <summary>A read-only pointer to a row whose evidence applies to an open goal.</summary>
public record GoalStep(GoalStepKind Kind, CharacterId? CharacterId, int? ItemId, long? Amount)
{
    public string? Name { get; init; }
    public CharacterId? FromCharacterId { get; init; }
    public MailRoutingRuleId? RuleId { get; init; }
    public PlanId? PlanId { get; init; }
    public Guid? Revision { get; init; }
    public int? StepIndex { get; init; }
    public int? RecipeId { get; init; }
    public FarmRouteId? RouteId { get; init; }
}
