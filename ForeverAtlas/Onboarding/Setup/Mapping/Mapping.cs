using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Onboarding.Setup.Mapping;

[Command]
public record SetCharacterContext(CharacterId CharacterId, WorkspaceId WorkspaceId, GameRegion? Region, GameRuleset? Ruleset, CharacterFaction? Faction) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public Result<CharacterContextSet, ValidationResult> Handle(CharacterDetail? character,
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace)
    {
        if (character is null || character.WorkspaceId.Value != (WorkspaceId?.Value ?? Guid.Empty) || workspace is null || workspace.IsDeleted)
            return ValidationResult.Error("Select an active character in this workspace.", [nameof(CharacterId)]);
        if (Region is null && Ruleset is null && Faction is null)
            return ValidationResult.Error("Choose at least one unknown context value.", [nameof(Region), nameof(Ruleset), nameof(Faction)]);
        if (Region is not null && (character.Region != GameRegion.Unknown || Region.Value is not ("US" or "EU" or "KR" or "TW" or "CN" or "OC")))
            return ValidationResult.Error("Choose a supported region for an unknown character region.", [nameof(Region)]);
        if (Ruleset is not null && (character.Ruleset != GameRuleset.Unknown || !GameRuleset.Known.Contains(Ruleset.Value)))
            return ValidationResult.Error("Choose a supported ruleset for an unknown character ruleset.", [nameof(Ruleset)]);
        if (Faction is not null && (character.Faction is "Alliance" or "Horde" || Faction.Value is not ("Alliance" or "Horde")))
            return ValidationResult.Error("Choose a supported faction for an unknown character faction.", [nameof(Faction)]);
        return new CharacterContextSet(Region, Ruleset, Faction?.Value);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("character-context-set")]
public record CharacterContextSet(GameRegion? Region, GameRuleset? Ruleset, string? Faction);
