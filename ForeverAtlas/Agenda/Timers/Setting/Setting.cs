using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.Timers.Setting;

/// <summary>
/// Records by hand when a character's cooldown or lockout is ready again. Leave the ready time empty to
/// track a timer whose state is not known.
/// </summary>
[Command]
public record SetCharacterTimer(
    WorkspaceId WorkspaceId,
    CharacterId CharacterId,
    TimerKind Kind,
    TimerLabel Label,
    TimerSharedGroup? SharedGroup,
    DateTimeOffset? ReadyAt) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() =>
        WorkspaceId is not null && CharacterId is not null && Label is { Value: var label } && !string.IsNullOrWhiteSpace(label)
            ? TimerId.For(WorkspaceId, CharacterId, Kind, label)
            : EventSourceId.Unspecified;

    public Result<CharacterTimerSet, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace) =>
        WorkspaceContents.OwnsCharacter(workspace, CharacterId)
            ? new CharacterTimerSet(
                WorkspaceId,
                CharacterId,
                Kind,
                Label.Value.Trim(),
                SharedGroup?.Value is { } sharedGroup && !string.IsNullOrWhiteSpace(sharedGroup) ? sharedGroup.Trim() : null,
                ReadyAt,
                TimerSource.Manual)
            : ValidationResult.Error("Character not found in this workspace.", [nameof(CharacterId)]);
}

public class SetCharacterTimerValidator : CommandValidator<SetCharacterTimer>
{
    public SetCharacterTimerValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Kind).IsInEnum();
        RuleFor(command => command.Label == null ? null : command.Label.Value)
            .NotEmpty().MaximumLength(120)
            .OverridePropertyName(nameof(SetCharacterTimer.Label));
        RuleFor(command => command.SharedGroup == null ? null : command.SharedGroup.Value)
            .MaximumLength(120)
            .OverridePropertyName(nameof(SetCharacterTimer.SharedGroup));
    }
}

/// <summary>
/// A character's timer was set. The ready time is an absolute instant; when it was recorded is the event's
/// occurred time unless undo restores the earlier recorded time.
/// </summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("character-timer-set")]
public record CharacterTimerSet(
    WorkspaceId WorkspaceId,
    CharacterId CharacterId,
    TimerKind Kind,
    string Label,
    string? SharedGroup,
    DateTimeOffset? ReadyAt,
    TimerSource Source,
    DateTimeOffset? RestoredRecordedAt = null);
