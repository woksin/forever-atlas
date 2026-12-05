using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Characters.Identity.Linking;

/// <summary>
/// Confirms that two roster entries are one character (ADR 0160). Nothing links on its own: this is the only way a
/// link is made. The alias leaves the roster and later observations of it are recorded on the kept character.
/// </summary>
[Command]
public record LinkCharacterIdentities(WorkspaceId WorkspaceId, CharacterId KeptCharacterId, CharacterId AliasCharacterId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(WorkspaceContents? workspace, IReadModels readModels)
    {
        if (workspace is not { IsDeleted: false })
        {
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        }
        if (!workspace.CharacterIds.Contains(KeptCharacterId.Value))
        {
            return ValidationResult.Error("Choose a character in this workspace.", [nameof(KeptCharacterId)]);
        }
        if (!workspace.CharacterIds.Contains(AliasCharacterId.Value))
        {
            return ValidationResult.Error("Choose a character in this workspace.", [nameof(AliasCharacterId)]);
        }

        // One step resolves every identity: a link never starts from or ends at an entry that is already an alias.
        var routes = workspace.IdentityRoutes ?? [];
        if (routes.Any(route => route.AliasCharacterId == AliasCharacterId.Value))
        {
            return ValidationResult.Error("This character is already linked. Undo that link first.", [nameof(AliasCharacterId)]);
        }
        if (routes.Any(route => route.AliasCharacterId == KeptCharacterId.Value))
        {
            return ValidationResult.Error("The character to keep is itself linked to another. Link to that character instead.", [nameof(KeptCharacterId)]);
        }
        if (routes.Any(route => route.KeptCharacterId == AliasCharacterId.Value))
        {
            return ValidationResult.Error("Other characters are linked to this one. Undo those links first.", [nameof(AliasCharacterId)]);
        }

        if (await readModels.GetInstanceById<CharacterDetail>(KeptCharacterId.Value) is not { } kept || kept.WorkspaceId != WorkspaceId)
        {
            return ValidationResult.Error("Choose a character in this workspace.", [nameof(KeptCharacterId)]);
        }
        if (await readModels.GetInstanceById<CharacterDetail>(AliasCharacterId.Value) is not { } alias || alias.WorkspaceId != WorkspaceId)
        {
            return ValidationResult.Error("Choose a character in this workspace.", [nameof(AliasCharacterId)]);
        }
        if (kept.Ruleset != alias.Ruleset)
        {
            return ValidationResult.Error("These characters are on different rulesets. Atlas does not link characters across rulesets.", [nameof(AliasCharacterId)]);
        }
        if (kept.IsOnDifferentRealm(alias))
        {
            return ValidationResult.Error("These characters are on different realms. Atlas does not link characters across realms.", [nameof(AliasCharacterId)]);
        }

        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(
        [
            new(WorkspaceId, new CharacterIdentitiesLinked(KeptCharacterId, AliasCharacterId)),
            new(AliasCharacterId, new CharacterIdentityAbsorbed(WorkspaceId, KeptCharacterId))
        ]);
    }
}

public class LinkCharacterIdentitiesValidator : CommandValidator<LinkCharacterIdentities>
{
    public LinkCharacterIdentitiesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.KeptCharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.AliasCharacterId).NotNull().NotEqual(CharacterId.NotSet)
            .Must((command, alias) => alias != command.KeptCharacterId).WithMessage("Choose two different characters.");
    }
}
