using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Stock.Claims;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workshop.Crafting.Crafters;

/// <summary>Evidence for a known recipe across the selected workspace's own active characters.</summary>
[ReadModel]
public record CraftingAnswer(bool IsDemo, CraftingRecipe[] Recipes)
{
    public static async Task<CraftingAnswer?> WhoCanCraft(
        WorkspaceId workspaceId, int? itemId, int? recipeId, IReadModels models, TimeProvider clock)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet || !HasSelection(itemId, recipeId)) return null;
        if (await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false } workspace) return null;

        var snapshot = await AccountSnapshot.Load(workspaceId, models, clock);
        snapshot = OwnCharacters(snapshot, workspace);
        var state = await ProfessionState.Load(workspaceId, snapshot, models);
        var recipes = recipeId is > 0
            ? new[] { state.Catalog.Find(recipeId.Value) }.OfType<CatalogRecipe>()
            : state.Catalog.Producing(itemId!.Value);
        var selected = recipes.Where(recipe => recipe.IsObserved || workspace.IsDemo).OrderBy(recipe => recipe.Name, StringComparer.Ordinal).ThenBy(recipe => recipe.RecipeId).ToArray();
        if (selected.Length == 0) return new(workspace.IsDemo, []);

        var balances = await StockBalances.Load(workspace, snapshot, models);
        var stock = selected.SelectMany(recipe => recipe.Reagents).Select(reagent => reagent.ItemId).Distinct()
            .ToDictionary(id => id, id => balances.ForItem(workspaceId, id, workspace.IsDemo));
        return new(workspace.IsDemo, [.. selected.Select(recipe => Describe(recipe, snapshot, state, stock))]);
    }

    static bool HasSelection(int? itemId, int? recipeId) =>
        (itemId is > 0 && recipeId is null) || (recipeId is > 0 && itemId is null);

    static AccountSnapshot OwnCharacters(AccountSnapshot snapshot, WorkspaceContents workspace)
    {
        var aliases = (workspace.IdentityRoutes ?? []).Select(route => route.AliasCharacterId).ToHashSet();
        var own = snapshot.Characters.Where(character => character.IsDemo == workspace.IsDemo && character.RetiredAt is null &&
            !aliases.Contains(character.Id.Value)).ToArray();
        var ids = own.Select(character => character.Id).ToHashSet();
        return snapshot with { Characters = own, Holdings = [.. snapshot.Holdings.Where(holding => ids.Contains(holding.CharacterId))] };
    }

    static CraftingRecipe Describe(CatalogRecipe recipe, AccountSnapshot snapshot, ProfessionState state, Dictionary<int, ItemStock> stock)
    {
        var professions = state.Professions.Where(profession => profession.ProfessionKey == recipe.ProfessionKey)
            .ToDictionary(profession => profession.CharacterId);
        HashSet<CharacterId> bookReaders = recipe.IsObserved
            ? state.Catalog.Recipes.Where(row => row.ProfessionKey == recipe.ProfessionKey).SelectMany(row => row.Observations)
                .Select(row => row.CharacterId).ToHashSet()
            : [];
        var context = new RecipeEvidence(recipe, state, snapshot.Now);
        var characters = snapshot.Characters.Select(character => DescribeCharacter(character, context,
            professions.GetValueOrDefault(character.Id), bookReaders.Contains(character.Id))).ToArray();
        return new(recipe.RecipeId, recipe.Name, recipe.ProfessionKey, recipe.IsObserved, recipe.HasKnownReagents,
            [.. characters.OrderByDescending(character => character.Knowledge == "known")],
            [.. recipe.Reagents.Select(reagent => new CraftingReagent(reagent.ItemId,
                reagent.Name ?? (recipe.IsObserved ? null : SyntheticCatalog.ItemLabel(reagent.ItemId)), reagent.Quantity, stock[reagent.ItemId],
                MailRoutes(reagent.ItemId, snapshot, characters)))]);
    }

    static CraftingCharacter DescribeCharacter(CharacterDetail character, RecipeEvidence evidence, EffectiveProfession? profession, bool readBook)
    {
        var recipe = evidence.Recipe;
        var seen = recipe.Observations.FirstOrDefault(row => row.CharacterId == character.Id);
        var knows = recipe.IsObserved ? seen is not null : profession?.Knows(recipe.RecipeId) == true;
        var knowledge = knows ? "known" : MissingRecipeKnowledge(character, profession, readBook, evidence.Now);
        var skill = profession is { SkillKnown: true } ? profession : null;
        var required = recipe.IsObserved ? (int?)null : recipe.RequiredSkill;
        var (state, readyAt) = evidence.Cooldown(character.Id, knows);
        return new(character.Id, character.Name.Value, knowledge, skill?.Skill, skill?.MaxSkill,
            skill?.RecordedAt, skill?.Source, seen?.ObservedAt, required, knows && (required is null || skill?.Skill >= required), state, readyAt);
    }

    static string MissingRecipeKnowledge(CharacterDetail character, EffectiveProfession? profession, bool readBook, DateTimeOffset now)
    {
        if (readBook) return "notSeen";
        return profession is null && character.ProfessionSkillLines is null && character.Professions is { Completeness: SectionCompleteness.Complete, ObservedAt: { } at } && at <= now
            ? "noProfession" : "notRead";
    }

    sealed record RecipeEvidence(CatalogRecipe Recipe, ProfessionState State, DateTimeOffset Now)
    {
        internal (string State, DateTimeOffset? ReadyAt) Cooldown(CharacterId character, bool knows)
        {
            if (!knows) return (ProfessionState.CooldownUnknown, null);
            if (Recipe.CooldownGroup is not { } group)
                return (Recipe.IsObserved ? ProfessionState.CooldownUnknown : ProfessionState.CooldownNone, null);

            return (State.CooldownStatus(character, group, Now), State.CooldownOf(character, group)?.ReadyAt);
        }
    }

    static CraftingMailRoute[] MailRoutes(int itemId, AccountSnapshot snapshot, CraftingCharacter[] crafters)
    {
        var byId = snapshot.Characters.ToDictionary(character => character.Id);
        var senders = snapshot.Holdings.Where(holding => holding.ItemId == itemId && holding.IsTransferable &&
            holding.ObservedAt <= snapshot.Now && holding.Knowledge == Knowledge.Known && holding.UnboundQuantity > 0 && byId.ContainsKey(holding.CharacterId))
            .GroupBy(holding => holding.CharacterId);
        return [.. senders.SelectMany(sender => crafters.Where(crafter => crafter.CanPlan && crafter.CharacterId != sender.Key &&
            SameMailScope(byId[sender.Key], byId[crafter.CharacterId]))
            .Select(crafter => new CraftingMailRoute(byId[sender.Key].Name.Value, crafter.Name, sender.Sum(holding => holding.UnboundQuantity))))];
    }

    static bool SameMailScope(CharacterDetail from, CharacterDetail to) =>
        Realm(from) is { } realm && !string.IsNullOrWhiteSpace(realm) && !string.Equals(realm, "Unknown", StringComparison.OrdinalIgnoreCase) &&
        string.Equals(realm, Realm(to), StringComparison.OrdinalIgnoreCase) && !TransferScope.Blockers(from, to).Any();

    static string? Realm(CharacterDetail character) => character.ClientBuild?.NormalizedRealm ?? character.ClientBuild?.Realm;
}

public record CraftingRecipe(int RecipeId, string Name, string ProfessionKey, bool IsObserved, bool HasKnownReagents,
    CraftingCharacter[] Characters, CraftingReagent[] Reagents);

public record CraftingCharacter(CharacterId CharacterId, string Name, string Knowledge, int? Skill, int? MaxSkill, DateTimeOffset? SkillAt,
    string? SkillSource, DateTimeOffset? RecipeAt, int? RequiredSkill, bool CanPlan, string Cooldown, DateTimeOffset? ReadyAt);

public record CraftingReagent(int ItemId, string? Name, int Required, ItemStock Stock, CraftingMailRoute[] MailRoutes);

public record CraftingMailRoute(string From, string To, long ObservedUnbound);
