using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Characters.Identity.Dismissing;

/// <summary>
/// Records that two entries are not one character, so the pair is not suggested again (ADR 0160). It links nothing
/// and does not stop the player from linking the two later.
/// </summary>
[Command]
public record DismissCharacterLinkSuggestion(WorkspaceId WorkspaceId, CharacterId EarlierCharacterId, CharacterId LaterCharacterId) : ICanProvideEventSourceId
{
    /// <summary>Dismissed pairs one workspace keeps; as many as a workspace export may carry.</summary>
    public const int MaximumDismissed = 5000;

    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<EventForEventSourceId>, ValidationResult> Handle(
        WorkspaceContents? workspace, CharacterIdentityLedger? ledger)
    {
        if (workspace is not { IsDeleted: false })
        {
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        }
        if (!workspace.CharacterIds.Contains(EarlierCharacterId.Value) || !workspace.CharacterIds.Contains(LaterCharacterId.Value))
        {
            return ValidationResult.Error("Choose characters in this workspace.", [nameof(EarlierCharacterId)]);
        }

        // Dismissing a pair again records nothing.
        if (ledger?.HasDismissed(EarlierCharacterId.Value, LaterCharacterId.Value) is true)
        {
            return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([]);
        }
        if (ledger?.Dismissed.Length >= MaximumDismissed)
        {
            return ValidationResult.Error("This workspace holds as many dismissed suggestions as it can keep.", [nameof(WorkspaceId)]);
        }

        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(
            [new(WorkspaceId, new CharacterLinkSuggestionDismissed(EarlierCharacterId, LaterCharacterId))]);
    }
}

public class DismissCharacterLinkSuggestionValidator : CommandValidator<DismissCharacterLinkSuggestion>
{
    public DismissCharacterLinkSuggestionValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.EarlierCharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor<CharacterId>(command => command.LaterCharacterId).NotNull().NotEqual(CharacterId.NotSet)
            .Must((command, later) => later != command.EarlierCharacterId).WithMessage("Choose two different characters.");
    }
}
