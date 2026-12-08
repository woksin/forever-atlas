using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Places.Removing;

[Command]
public record RemovePlaceNote(WorkspaceId WorkspaceId, PlaceNoteId NoteId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<PlaceNoteRemoved, ValidationResult> Handle(WorkspaceContents? workspace, PlaceNoteBook? book)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        return book?.Notes.Any(note => note.Id == NoteId) == true
            ? new PlaceNoteRemoved(NoteId)
            : ValidationResult.Error("That place note is no longer in this workspace.", [nameof(NoteId)]);
    }
}

public class RemovePlaceNoteValidator : CommandValidator<RemovePlaceNote>
{
    public RemovePlaceNoteValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.NoteId).NotNull().NotEqual(PlaceNoteId.NotSet);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("place-note-removed")]
public record PlaceNoteRemoved(PlaceNoteId Id);
