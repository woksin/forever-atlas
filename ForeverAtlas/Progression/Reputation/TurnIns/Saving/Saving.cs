using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Reputation.ObservationHistory;
using ForeverAtlas.Progression.Reputation.TurnIns.Planning;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Reputation.TurnIns.Saving;

[Command]
public record SaveReputationTurnIn(
    WorkspaceId WorkspaceId, CharacterId CharacterId, FactionKey FactionId, ItemKey? ItemId, [property: NotAudited] TurnInItemName? ItemName,
    TurnInItemCount ItemsPerHandIn, TurnInReputationGain? TypedReputation, [property: NotAudited] TurnInSampleId? ConfirmedSampleId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<ReputationTurnInSaved[], ValidationResult> Handle(
        WorkspaceContents? workspace, TurnInRecipeBook? book, [LookUpBy(nameof(CharacterId))] CharacterDetail? character,
        [LookUpBy(nameof(CharacterId))] ReputationObservationHistory? history, TimeProvider clock)
    {
        if (!CanSave(workspace, character))
            return ValidationResult.Error("Choose an active character in this workspace.", [nameof(CharacterId)]);
        var factionId = FactionId?.Value ?? 0;
        var itemsPerHandIn = ItemsPerHandIn?.Value ?? 0;
        if (!TurnInRecipe.ValidInput(factionId, ItemId?.Value, ItemName?.Value, itemsPerHandIn))
            return ValidationResult.Error("Enter a faction, either an item id or a plain item name, and a valid hand-in count.", [nameof(ItemId), nameof(ItemName), nameof(ItemsPerHandIn)]);
        var previous = book?.Find(factionId);
        if (previous is null && book?.Recipes.Length >= TurnInRecipeBook.MaximumEntries)
            return ValidationResult.Error("Remove a reputation turn-in recipe before adding another.", [nameof(FactionId)]);

        var sample = LearnedSample(history, factionId, clock.GetUtcNow());
        var gain = ConfirmedSampleId is null ? TypedReputation?.Value : sample?.Gain;
        if (gain is not { } amount || !TurnInRecipe.ValidAmount(amount))
            return ValidationResult.Error("Enter a positive reputation gain or choose comparable observations around one hand-in.", [nameof(TypedReputation), nameof(ConfirmedSampleId)]);

        var recipe = new TurnInRecipe(factionId, ItemId?.Value, ItemName?.Value, itemsPerHandIn, amount, sample?.Observation).Trimmed();
        return previous == recipe ? Array.Empty<ReputationTurnInSaved>() : new[] { new ReputationTurnInSaved(WorkspaceId, recipe) };
    }

    bool CanSave(WorkspaceContents? workspace, CharacterDetail? character) =>
        workspace is { IsDeleted: false, IsDemo: false } && workspace.Id == WorkspaceId &&
        character is { RetiredAt: null, IsDemo: false } && character.Id == CharacterId && character.WorkspaceId == WorkspaceId &&
        WorkspaceContents.OwnsCharacter(workspace, CharacterId);

    TurnInSample? LearnedSample(ReputationObservationHistory? history, int factionId, DateTimeOffset now) =>
        TypedReputation is null && ConfirmedSampleId is { Value.Length: > 0 and <= 39 }
            ? TurnInSamples.For(history, factionId, now).FirstOrDefault(sample => sample.Id == ConfirmedSampleId) : null;
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("reputation-turn-in-saved")]
public record ReputationTurnInSaved(WorkspaceId WorkspaceId, TurnInRecipe Recipe);
