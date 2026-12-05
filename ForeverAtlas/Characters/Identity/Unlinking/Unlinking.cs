using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Characters.Identity.Unlinking;

/// <summary>
/// Undoes a confirmed link (ADR 0160). The alias is back on the roster and later observations of it are recorded on
/// it again. What was recorded on the kept character while the link stood stays there.
/// </summary>
[Command]
public record UnlinkCharacterIdentities(WorkspaceId WorkspaceId, CharacterId AliasCharacterId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<EventForEventSourceId>, ValidationResult> Handle(WorkspaceContents? workspace)
    {
        if (workspace is not { IsDeleted: false })
        {
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        }
        if ((workspace.IdentityRoutes ?? []).FirstOrDefault(route => route.AliasCharacterId == AliasCharacterId.Value) is not { } link)
        {
            return ValidationResult.Error("This character is not linked to another.", [nameof(AliasCharacterId)]);
        }

        CharacterId kept = new(link.KeptCharacterId);
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(
        [
            new(WorkspaceId, new CharacterIdentitiesUnlinked(kept, AliasCharacterId)),
            new(AliasCharacterId, new CharacterIdentityReleased(WorkspaceId, kept))
        ]);
    }
}

public class UnlinkCharacterIdentitiesValidator : CommandValidator<UnlinkCharacterIdentities>
{
    public UnlinkCharacterIdentitiesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.AliasCharacterId).NotNull().NotEqual(CharacterId.NotSet);
    }
}
