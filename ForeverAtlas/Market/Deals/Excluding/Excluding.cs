using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Deals.Excluding;

[Command]
public record SetDealItemExclusion(WorkspaceId WorkspaceId, ItemKey ItemId, bool Excluded)
{
    public async Task<Result<DealPreferencesId, ValidationResult>> Provide(WorkspaceContents? workspace, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        var decision = DealPreferencesId.Active(WorkspaceId, workspace);
        if (!Excluded || !decision.TryGetResult(out var id)) return decision;

        if (!await RuleCapacityCheck.Allows(new CheckDealExclusionCapacity(id, ItemId), pipeline, cancellationToken))
        {
            return ValidationResult.Error($"At most {DealPreferences.MaximumExcludedItems} items can be excluded.", [nameof(ItemId)]);
        }

        return decision;
    }

    public EventForEventSourceId Handle(DealPreferencesId id) => new(id, new DealItemExclusionChanged(ItemId?.Value ?? 0, Excluded));
}

[Command, ProtocolOnly]
internal sealed record CheckDealExclusionCapacity(DealPreferencesId PreferencesSource, ItemKey ItemId)
{
    public bool Handle([LookUpBy(nameof(PreferencesSource))] DealPreferences? preferences)
    {
        RuleCapacityCheck.RequireReadProtection();
        var ids = preferences?.ExcludedItemIds ?? [];
        return ids.Length < DealPreferences.MaximumExcludedItems || ids.Contains(ItemId?.Value ?? 0);
    }
}

public class SetDealItemExclusionValidator : CommandValidator<SetDealItemExclusion>
{
    public SetDealItemExclusionValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ItemId == null ? 0 : command.ItemId.Value)
            .GreaterThan(0)
            .OverridePropertyName(nameof(SetDealItemExclusion.ItemId));
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("deal-item-exclusion-changed")]
public record DealItemExclusionChanged(int ItemId, bool Excluded);
