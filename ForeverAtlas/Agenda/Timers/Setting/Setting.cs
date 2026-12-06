using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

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
    string Label,
    string? SharedGroup,
    DateTimeOffset? ReadyAt) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() =>
        WorkspaceId is not null && CharacterId is not null && !string.IsNullOrWhiteSpace(Label)
            ? TimerId.For(WorkspaceId, CharacterId, Kind, Label)
            : EventSourceId.Unspecified;

    public Result<CharacterTimerSet, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace) =>
        WorkspaceContents.OwnsCharacter(workspace, CharacterId)
            ? new CharacterTimerSet(
                WorkspaceId,
                CharacterId,
                Kind,
                Label.Trim(),
                string.IsNullOrWhiteSpace(SharedGroup) ? null : SharedGroup.Trim(),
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
        RuleFor(command => command.Label).NotEmpty().MaximumLength(120);
        RuleFor(command => command.SharedGroup).MaximumLength(120);
    }
}

/// <summary>
/// A character's timer was set. The ready time is an absolute instant; when it was recorded is the event's
/// occurred time unless undo restores the earlier recorded time.
/// </summary>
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
