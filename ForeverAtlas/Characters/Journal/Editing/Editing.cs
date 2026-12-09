using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.Journal.Editing;

[Command]
public record EditJournalNote(WorkspaceId WorkspaceId, JournalNoteId NoteId, [property: NotAudited] JournalNoteDetails Details) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<JournalNoteEdited>, ValidationResult>> Handle(
        WorkspaceContents? workspace, JournalNoteBook? book, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        var note = book?.Find(NoteId);
        if (note is null || !WorkspaceContents.OwnsCharacter(workspace, note.CharacterId))
            return ValidationResult.Error("That journal note is no longer in this workspace.", [nameof(NoteId)], reasonDetail: "missing");
        var details = Details.Normalized();
        if (note.Details.Matches(details)) return Result<IEnumerable<JournalNoteEdited>, ValidationResult>.Success([]);
        if (details.SessionId is { } sessionId && sessionId != note.Details.SessionId &&
            !await new CheckJournalSessionLink(WorkspaceId, sessionId, note.CharacterId).IsAllowed(pipeline, cancellationToken))
            return ValidationResult.Error("Choose a session recorded for this character.", [nameof(Details)], reasonDetail: "session");
        return Result<IEnumerable<JournalNoteEdited>, ValidationResult>.Success([new(NoteId, details)]);
    }
}

public class EditJournalNoteValidator : CommandValidator<EditJournalNote>
{
    public EditJournalNoteValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor<JournalNoteId>(command => command.NoteId).Must(id => id is { } && id.Value != Guid.Empty);
        RuleFor(command => command.Details).Must(JournalNoteDetails.IsValid)
            .WithMessage("Enter a note and keep its text, tags, and activity within their limits.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("character-journal-note-edited")]
public record JournalNoteEdited(JournalNoteId Id, JournalNoteDetails Details);
