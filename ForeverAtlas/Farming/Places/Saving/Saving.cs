using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using FluentValidation;
using Cratis.Monads;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Places.Saving;

[Command]
public record SavePlaceNote(WorkspaceId WorkspaceId, PlaceNoteId NoteId, [property: NotAudited] PlaceNoteDetails Details, bool IsNew) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<PlaceNoteSaved, ValidationResult> Handle(WorkspaceContents? workspace, PlaceNoteBook? book, GoalTree? goals)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        var existing = book?.Notes.FirstOrDefault(note => note.Id == NoteId);
        if (IsNew && existing is not null)
            return ValidationResult.Error("That place note already exists.", [nameof(NoteId)]);
        if (!IsNew && existing is null)
            return ValidationResult.Error("That place note is no longer in this workspace.", [nameof(NoteId)]);
        if (IsNew && book?.Notes.Length >= PlaceNoteBook.MaximumNotes)
            return ValidationResult.Error($"Remove a place note first. The workspace holds up to {PlaceNoteBook.MaximumNotes} notes.", [nameof(NoteId)]);

        var details = Details.Normalized();
        if (details.Attachment?.GoalId is { } goal && details.Attachment != existing?.Details.Attachment &&
            goals?.Goals.Any(candidate => candidate.Id.Value == goal) != true)
            return ValidationResult.Error("Choose a goal from this workspace.", [nameof(Details)]);

        return new PlaceNoteSaved(NoteId, details);
    }
}

public class SavePlaceNoteValidator : CommandValidator<SavePlaceNote>
{
    public SavePlaceNoteValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.NoteId).NotNull().NotEqual(PlaceNoteId.NotSet);
        RuleFor(command => command.Details).NotNull().SetValidator(new PlaceNoteDetailsValidator());
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("place-note-saved")]
public record PlaceNoteSaved(PlaceNoteId Id, PlaceNoteDetails Details);

/// <summary>Returns a place note to its earlier authored details and save time.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("place-note-restored")]
public record PlaceNoteRestored(PlaceNoteId Id, PlaceNoteDetails Details, DateTimeOffset SavedAt);
