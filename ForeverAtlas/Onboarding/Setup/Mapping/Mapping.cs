using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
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
        if (Region is not null && character.Region != GameRegion.Unknown)
            return ValidationResult.Error("Choose a supported region for an unknown character region.", [nameof(Region)]);
        if (Ruleset is not null && character.Ruleset != GameRuleset.Unknown)
            return ValidationResult.Error("Choose a supported ruleset for an unknown character ruleset.", [nameof(Ruleset)]);
        if (Faction is not null && character.Faction is "Alliance" or "Horde")
            return ValidationResult.Error("Choose a supported faction for an unknown character faction.", [nameof(Faction)]);
        return new CharacterContextSet(Region, Ruleset, Faction?.Value);
    }
}

public class SetCharacterContextValidator : CommandValidator<SetCharacterContext>
{
    public SetCharacterContextValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleFor(command => command.Region == null ? null : command.Region.Value).OverridePropertyName(nameof(SetCharacterContext.Region)).Must(region => region is null || region is "US" or "EU" or "KR" or "TW" or "CN" or "OC")
            .WithMessage("Choose a supported region for an unknown character region.");
        RuleFor(command => command.Ruleset == null ? null : command.Ruleset.Value).OverridePropertyName(nameof(SetCharacterContext.Ruleset))
            .Must(ruleset => ruleset is null || GameRuleset.Known.Contains(ruleset))
            .WithMessage("Choose a supported ruleset for an unknown character ruleset.");
        RuleFor(command => command.Faction == null ? null : command.Faction.Value).OverridePropertyName(nameof(SetCharacterContext.Faction)).Must(faction => faction is null || faction is "Alliance" or "Horde")
            .WithMessage("Choose a supported faction for an unknown character faction.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("character-context-set")]
public record CharacterContextSet(GameRegion? Region, GameRuleset? Ruleset, string? Faction);
