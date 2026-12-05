using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Deals.Excluding;

[Command]
public record SetDealItemExclusion(WorkspaceId WorkspaceId, int ItemId, bool Excluded)
{
    public async Task<Result<DealPreferencesId, ValidationResult>> Provide(WorkspaceContents? workspace, IReadModels models)
    {
        if (workspace is { IsDeleted: false } && Excluded)
        {
            var current = await DealPreferences.Load(WorkspaceId, models);
            if (current.ExcludedItemIds.Length >= DealPreferences.MaximumExcludedItems && !current.ExcludedItemIds.Contains(ItemId))
            {
                return ValidationResult.Error($"At most {DealPreferences.MaximumExcludedItems} items can be excluded.", [nameof(ItemId)]);
            }
        }

        return DealPreferencesId.Active(WorkspaceId, workspace);
    }

    public EventForEventSourceId Handle(DealPreferencesId id) => new(id, new DealItemExclusionChanged(ItemId, Excluded));
}

public class SetDealItemExclusionValidator : CommandValidator<SetDealItemExclusion>
{
    public SetDealItemExclusionValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ItemId).GreaterThan(0);
    }
}

[EventType("deal-item-exclusion-changed")]
public record DealItemExclusionChanged(int ItemId, bool Excluded);
