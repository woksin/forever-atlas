using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Reputation.ObservationHistory;
using ForeverAtlas.Progression.Reputation.TurnIns.Planning;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.Reputation.TurnIns.Saving;

[Command]
public record SaveReputationTurnIn(
    WorkspaceId WorkspaceId, CharacterId CharacterId, int FactionId, int? ItemId, [property: NotAudited] string? ItemName,
    int ItemsPerHandIn, int? TypedReputation, [property: NotAudited] string? ConfirmedSampleId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<ReputationTurnInSaved[], ValidationResult> Handle(
        WorkspaceContents? workspace, TurnInRecipeBook? book, [LookUpBy(nameof(CharacterId))] CharacterDetail? character,
        [LookUpBy(nameof(CharacterId))] ReputationObservationHistory? history, TimeProvider clock)
    {
        if (!CanSave(workspace, character))
            return ValidationResult.Error("Choose an active character in this workspace.", [nameof(CharacterId)]);
        if (!TurnInRecipe.ValidInput(FactionId, ItemId, ItemName, ItemsPerHandIn))
            return ValidationResult.Error("Enter a faction, either an item id or a plain item name, and a valid hand-in count.", [nameof(ItemId), nameof(ItemName), nameof(ItemsPerHandIn)]);
        var previous = book?.Find(FactionId);
        if (previous is null && book?.Recipes.Length >= TurnInRecipeBook.MaximumEntries)
            return ValidationResult.Error("Remove a reputation turn-in recipe before adding another.", [nameof(FactionId)]);

        var sample = LearnedSample(history, clock.GetUtcNow());
        var gain = ConfirmedSampleId is null ? TypedReputation : sample?.Gain;
        if (gain is not { } amount || !TurnInRecipe.ValidAmount(amount))
            return ValidationResult.Error("Enter a positive reputation gain or choose comparable observations around one hand-in.", [nameof(TypedReputation), nameof(ConfirmedSampleId)]);

        var recipe = new TurnInRecipe(FactionId, ItemId, ItemName, ItemsPerHandIn, amount, sample?.Observation).Trimmed();
        return previous == recipe ? Array.Empty<ReputationTurnInSaved>() : new[] { new ReputationTurnInSaved(WorkspaceId, recipe) };
    }

    bool CanSave(WorkspaceContents? workspace, CharacterDetail? character) =>
        workspace is { IsDeleted: false, IsDemo: false } && workspace.Id == WorkspaceId &&
        character is { RetiredAt: null, IsDemo: false } && character.Id == CharacterId && character.WorkspaceId == WorkspaceId &&
        WorkspaceContents.OwnsCharacter(workspace, CharacterId);

    TurnInSample? LearnedSample(ReputationObservationHistory? history, DateTimeOffset now) =>
        TypedReputation is null && ConfirmedSampleId is { Length: > 0 and <= 39 }
            ? TurnInSamples.For(history, FactionId, now).FirstOrDefault(sample => sample.Id == ConfirmedSampleId) : null;
}

[EventType("reputation-turn-in-saved")]
public record ReputationTurnInSaved(WorkspaceId WorkspaceId, TurnInRecipe Recipe);
