// Frozen legacy oracle (D5, D25): no new members.
using Cratis.Chronicle.Events;
using ForeverAtlas.Progression.Reputation.TurnIns;
using ForeverAtlas.Progression.Reputation.TurnIns.Planning;
using ForeverAtlas.Progression.Reputation.TurnIns.Removing;
using ForeverAtlas.Progression.Reputation.TurnIns.Saving;

namespace ForeverAtlas.Workspaces.Changes.Journal;

public record ReputationTurnInChange(int FactionId, TurnInRecipe? Before, TurnInRecipe? After);

internal partial record StreamChanges
{
    public TurnInRecipeBook? TurnIns { get; init; }

    internal static StreamChanges Reduce(ReputationTurnInSaved saved, StreamChanges? current, EventContext context) =>
        TurnInChanged(Start(current, context, saved.WorkspaceId), context, saved.Recipe.FactionId,
            TurnInRecipeBook.Reduce(saved, current?.TurnIns), RecentChangeKind.ReputationTurnInSaved);

    internal static StreamChanges Reduce(ReputationTurnInRemoved removed, StreamChanges? current, EventContext context) =>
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
