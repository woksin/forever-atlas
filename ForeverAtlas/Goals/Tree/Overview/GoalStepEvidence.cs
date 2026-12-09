using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.MailRouting.Planning;
using ForeverAtlas.Inventory.Restock.Shortfall;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workshop.Production.Plan;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Goals.Tree.Overview;

/// <summary>Existing rows for the workspace, not stored as part of the goal tree.</summary>
sealed record GoalStepEvidence(MailPlan? Mail, RestockCharacter[] Restock, SavedPlan[] Plans, FarmSessionView[] Sessions)
{
    internal static readonly GoalStepEvidence Empty = new(null, [], [], []);

    internal static IObservable<GoalStepEvidence> Observe(WorkspaceId workspace, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
            MailPlan.MailPlanForWorkspace(workspace, models, clock),
            RestockOverview.RestockInWorkspace(workspace, models, clock),
            SavedPlan.SavedPlansInWorkspace(workspace, models),
            FarmSessionView.SessionsInWorkspace(workspace, models),
            (mail, restock, plans, sessions) => new GoalStepEvidence(
                mail.FirstOrDefault(), restock.FirstOrDefault()?.Characters ?? [], [.. plans], [.. sessions]));

    internal IEnumerable<GoalStep> ForItems(int itemId, IReadOnlySet<CharacterId> scope, IReadOnlySet<CharacterId> active, GoalEvidence evidence)
    {
        if (MailFor(itemId, scope, active) is { } mail) yield return mail;
        if (RestockFor(itemId, scope) is { } restock) yield return restock;
        if ((PlanFor(itemId, scope, active, evidence) ?? RecipeFor(itemId, scope, evidence)) is { } workshop) yield return workshop;
        if (Farm(evidence.Snapshot, scope.Contains, itemId) is { } farm) yield return farm;
    }

    GoalStep? MailFor(int itemId, IReadOnlySet<CharacterId> scope, IReadOnlySet<CharacterId> active)
    {
        if (Mail is null) return null;
        var fitsBags = Mail.DestinationCapacity.Where(row => row.Status == MailCapacityStatus.FitsBags)
            .Select(row => row.DestinationId).ToHashSet();
        return (from source in Mail.Sources
                where active.Contains(source.CharacterId) && !scope.Contains(source.CharacterId)
                from line in source.Lines
                where line.ItemId == itemId && line.Status == MailLineStatus.Ready && line.Quantity > 0 &&
                    scope.Contains(line.DestinationId) && fitsBags.Contains(line.DestinationId)
                orderby line.Quantity descending, source.CharacterId.Value
                select new GoalStep(GoalStepKind.MailRoute, line.DestinationId, itemId, line.Quantity)
                {
                    Name = line.DestinationName,
                    FromCharacterId = source.CharacterId,
                    RuleId = line.RuleId
                }).FirstOrDefault();
    }

    GoalStep? RestockFor(int itemId, IReadOnlySet<CharacterId> scope) =>
        (from character in Restock
         where scope.Contains(character.CharacterId)
         from line in character.Lines
         where line.ItemId == itemId && line.Shortfall > 0
         orderby line.Shortfall descending, character.CharacterId.Value
         select new GoalStep(GoalStepKind.RestockTarget, character.CharacterId, itemId, line.Shortfall) { Name = character.CharacterName })
        .FirstOrDefault();

    GoalStep? PlanFor(int itemId, IReadOnlySet<CharacterId> scope, IReadOnlySet<CharacterId> active, GoalEvidence evidence) =>
        Plans.Where(saved => PlanNeeds.IsUnfinished(saved) && saved.Snapshot.Plan.Status != ProductionPlan.Blocked &&
                saved.Snapshot.Plan.ProducerId is { } producer && scope.Contains(producer))
            .OrderByDescending(saved => saved.SnapshotAt).ThenBy(saved => saved.Id.Value)
            .Where(saved => MakesItem(saved.Snapshot.Plan, itemId, evidence))
            .Select(saved => PlanStep(saved, itemId, active, evidence.Snapshot.IsDemo)).OfType<GoalStep>().FirstOrDefault();

    static bool MakesItem(ProductionPlan plan, int itemId, GoalEvidence evidence)
    {
        var recipe = evidence.Professions.Catalog.Find(plan.RecipeId);
        if (recipe is null || recipe.Output.ItemId != itemId || !HasRecipeFacts(recipe, evidence.Snapshot.IsDemo)) return false;
        return evidence.Professions.Professions.Any(profession => profession.CharacterId == plan.ProducerId && KnowsRecipe(profession, recipe));
    }

    static GoalStep? PlanStep(SavedPlan saved, int itemId, IReadOnlySet<CharacterId> active, bool isDemo)
    {
        var plan = saved.Snapshot.Plan;
        var shopping = plan.Shopping.ToArray();
        var transfers = plan.Transfers.ToArray();
        var completed = saved.CompletedSteps.ToHashSet();
        var openTransfers = transfers.Where((_, index) => !completed.Contains(shopping.Length + index));
        if (openTransfers.Any(line => !line.IsSameFaction || !active.Contains(line.FromCharacterId))) return null;

        var openCrafts = plan.CraftSteps.Where((_, index) => !completed.Contains(shopping.Length + transfers.Length + index)).ToArray();
        if (!CanFinishCrafting(plan.RecipeId, openCrafts, active, isDemo)) return null;

        var next = Enumerable.Range(0, saved.Snapshot.StepCount).First(index => !completed.Contains(index));
        var purchase = next < shopping.Length ? shopping[next] : null;
        return new(purchase is null ? GoalStepKind.ProductionPlan : GoalStepKind.ShoppingNeed,
            plan.ProducerId, purchase?.ItemId ?? itemId, purchase?.Quantity)
        {
            Name = purchase?.Name ?? saved.Name?.Value ?? string.Empty,
            PlanId = saved.Id,
            Revision = saved.Revision,
            StepIndex = next
        };
    }

    static bool CanFinishCrafting(int recipeId, CraftStep[] crafts, IReadOnlySet<CharacterId> active, bool isDemo) =>
        crafts.Any(step => !step.IsIntermediate && step.RecipeId == recipeId) &&
        crafts.All(step => step.CrafterId is { } id && active.Contains(id) && (isDemo || step.CatalogSource == "observed"));

    static GoalStep? RecipeFor(int itemId, IReadOnlySet<CharacterId> scope, GoalEvidence evidence) =>
        (from recipe in evidence.Professions.Catalog.Producing(itemId)
         where HasRecipeFacts(recipe, evidence.Snapshot.IsDemo)
         from profession in evidence.Professions.Professions
         where scope.Contains(profession.CharacterId) && KnowsRecipe(profession, recipe)
         orderby recipe.RecipeId, profession.CharacterId.Value
         select new GoalStep(GoalStepKind.Recipe, profession.CharacterId, itemId, null) { Name = recipe.Name, RecipeId = recipe.RecipeId })
        .FirstOrDefault();

    static bool HasRecipeFacts(CatalogRecipe recipe, bool isDemo) => recipe.HasKnownReagents && (recipe.IsObserved || isDemo);

    static bool KnowsRecipe(EffectiveProfession profession, CatalogRecipe recipe) =>
        profession.ProfessionKey == recipe.ProfessionKey && profession.Knows(recipe.RecipeId) &&
        (recipe.IsObserved || profession.SkillKnown && profession.Skill >= recipe.RequiredSkill);

    internal GoalStep? Farm(AccountSnapshot snapshot, Func<CharacterId, bool> inScope, int? itemId)
    {
        // The only addressable routes are the synthetic catalog. A real session tagged with one does not validate its route.
        if (!snapshot.IsDemo) return null;
        return (from session in Sessions
             where IsRecordedSession(session, snapshot) && session.CharacterId is { } character && inScope(character) && ShowsGain(session, itemId)
             let route = FarmRouteCatalog.Find(session.RouteId)
             where route is not null
             orderby session.EndedAt descending, session.Id.Value
             select new GoalStep(GoalStepKind.FarmRoute, session.CharacterId, itemId, null) { Name = route.Name, RouteId = route.Id })
            .FirstOrDefault();
    }

    static bool IsRecordedSession(FarmSessionView session, AccountSnapshot snapshot) =>
        session.State == FarmSessionState.Ended && session.EndedAt is { } endedAt && endedAt <= snapshot.Now;

    static bool ShowsGain(FarmSessionView session, int? itemId) => itemId is { } item
        ? session.Loot.Any(line => line.ItemId == item && line.Quantity > 0)
        : session.RealizedNetCopper > 0;
}
