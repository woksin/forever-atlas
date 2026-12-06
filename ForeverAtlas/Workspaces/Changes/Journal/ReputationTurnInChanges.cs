using ForeverAtlas.Progression.Reputation.TurnIns;
using ForeverAtlas.Progression.Reputation.TurnIns.Planning;
using ForeverAtlas.Progression.Reputation.TurnIns.Removing;
using ForeverAtlas.Progression.Reputation.TurnIns.Saving;

namespace ForeverAtlas.Workspaces.Changes.Journal;

public record ReputationTurnInChange(int FactionId, TurnInRecipe? Before, TurnInRecipe? After);

public partial record StreamChanges
{
    public TurnInRecipeBook? TurnIns { get; init; }

    public static StreamChanges Reduce(ReputationTurnInSaved saved, StreamChanges? current, EventContext context) =>
        TurnInChanged(Start(current, context, saved.WorkspaceId), context, saved.Recipe.FactionId,
            TurnInRecipeBook.Reduce(saved, current?.TurnIns), RecentChangeKind.ReputationTurnInSaved);

    public static StreamChanges Reduce(ReputationTurnInRemoved removed, StreamChanges? current, EventContext context) =>
        TurnInChanged(Start(current, context, removed.WorkspaceId), context, removed.FactionId,
            TurnInRecipeBook.Reduce(removed, current?.TurnIns), RecentChangeKind.ReputationTurnInRemoved);

    static StreamChanges TurnInChanged(StreamChanges current, EventContext context, int factionId, TurnInRecipeBook? book, RecentChangeKind kind)
    {
        var before = current.TurnIns?.Find(factionId);
        var after = book?.Find(factionId);
        var recipe = after ?? before;
        return (current with { TurnIns = book }).Record(context, kind, $"reputation-turn-in:{factionId}", current.State,
            recipe?.ItemName ?? $"#{recipe?.ItemId ?? factionId}", null, recipe?.ItemId, turnIn: new(factionId, before, after));
    }
}
