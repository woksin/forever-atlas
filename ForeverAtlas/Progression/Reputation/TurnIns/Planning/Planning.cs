using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Mailbox.Expiring;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Inventory.Availability.Listing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Progression.Reputation.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.Reputation.TurnIns.Planning;

public record TurnInRange(decimal Low, decimal High);

public record TurnInStockEvidence(string Location, long? ObservedQuantity, DateTimeOffset? OldestAt, DateTimeOffset? NewestAt, bool FreshAndComplete);

public record TurnInPlan(
    TurnInRecipe Recipe, int? ItemId, string? ItemName, TurnInStockEvidence[] Stock, TurnInRange? HandIns,
    TurnInRange? Reputation, bool HasGoal, DateTimeOffset? StandingAt, TurnInRange? GoalShortfall, long? ShoppingQuantity);

[ReadModel]
public record TurnInPlanning(TurnInPlan[] Plans)
{
    [NotAnExport("Reads private reputation recipes and derives current inventory and goal advice.")]
    public static ISubject<IEnumerable<TurnInPlanning>> TurnInsForCharacter(
        WorkspaceId workspaceId, CharacterId characterId, IReadModels models, TimeProvider clock) => Observable.CombineLatest(
            models.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDemo && !row.IsDeleted),
            models.Observe<TurnInRecipeBook>(row => row.Id == workspaceId),
            LinkedObservations.Observe(workspaceId, models),
            models.Observe<WorkspaceAvailabilityPolicy>(row => row.WorkspaceId == workspaceId),
            models.Observe<CharacterObservedMail>(row => row.WorkspaceId == workspaceId),
            models.Observe<ItemInfo>(row => row.WorkspaceId == workspaceId),
            ReputationState.ReputationStateForCharacter(characterId, models),
            (workspaces, books, characters, policies, mail, items, standings) =>
            {
                if (!workspaces.Any(row => WorkspaceContents.OwnsCharacter(row, characterId)) ||
                    characters.FirstOrDefault(row => row.Id == characterId && !row.IsDemo) is not { } character)
                    return (IEnumerable<TurnInPlanning>)[];
                var recipes = books.FirstOrDefault()?.Recipes ?? [];
                if (recipes.Length == 0) return [new([])];
                var stock = AccountSnapshot.From(characters, [], policies, mail, clock.GetUtcNow());
                return [new(TurnInPlans.For(recipes, character, stock, items, standings.FirstOrDefault()))];
            }).AsLiveQuery();
}
