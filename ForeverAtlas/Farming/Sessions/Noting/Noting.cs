using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Sessions.Noting;

[Command]
public record AddFarmSessionNote(WorkspaceId WorkspaceId, FarmSessionId SessionId, FarmSessionNoteText Text) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => SessionId is null ? EventSourceId.Unspecified : SessionId;

    public Result<FarmSessionNoteAdded, ValidationResult> Handle(
        FarmSession? session, [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace) =>
        session is null || session.WorkspaceId != WorkspaceId || workspace is not { IsDeleted: false }
            ? ValidationResult.Error("The farm session does not exist.", [nameof(SessionId)])
            : session.Notes.Count() >= SessionLimits.MaxLinesPerSession
                ? ValidationResult.Error("The session holds too many notes.", [nameof(SessionId)])
                : new FarmSessionNoteAdded(Text.Value);
}

public class AddFarmSessionNoteValidator : CommandValidator<AddFarmSessionNote>
{
    public AddFarmSessionNoteValidator() =>
        RuleFor(command => command.Text == null ? null : command.Text.Value)
            .NotEmpty().MaximumLength(SessionLimits.MaxTextLength)
            .OverridePropertyName(nameof(AddFarmSessionNote.Text));
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-session-note-added")]
public record FarmSessionNoteAdded(string Text);
