using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Characters.Journal.Adding;

[Command]
public record AddJournalNote(WorkspaceId WorkspaceId, JournalNoteId NoteId, CharacterId CharacterId,
    [property: NotAudited] JournalNoteDetails Details) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<JournalNoteAdded, ValidationResult>> Handle(WorkspaceContents? workspace, JournalNoteBook? book, IDecisionReads reads)
    {
        if (!WorkspaceContents.OwnsCharacter(workspace, CharacterId))
            return ValidationResult.Error("Choose a character in this workspace.", [nameof(CharacterId)], reasonDetail: "character");
        if (book?.Find(NoteId) is not null)
            return ValidationResult.Error("That journal note already exists.", [nameof(NoteId)], reasonDetail: "duplicate");
        if (book?.Notes.Length >= JournalNoteBook.MaximumNotes)
            return ValidationResult.Error($"Remove a journal note first. The workspace holds up to {JournalNoteBook.MaximumNotes} notes.", [nameof(NoteId)], reasonDetail: "limit");
        if (!await Details.CanAttachToSession(WorkspaceId, CharacterId, reads))
            return ValidationResult.Error("Choose a session recorded for this character.", [nameof(Details)], reasonDetail: "session");
        return new JournalNoteAdded(NoteId, CharacterId, Details.Normalized());
    }
}

public class AddJournalNoteValidator : CommandValidator<AddJournalNote>
{
    public AddJournalNoteValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.NoteId).Must(id => id is { } && id.Value != Guid.Empty);
        RuleFor(command => command.CharacterId).NotNull();
        RuleFor(command => command.Details).Must(JournalNoteDetails.IsValid)
            .WithMessage("Enter a note and keep its text, tags, and activity within their limits.");
    }
}

[EventType("character-journal-note-added")]
public record JournalNoteAdded(JournalNoteId Id, CharacterId CharacterId, JournalNoteDetails Details);

[EventType("character-journal-note-restored")]
public record JournalNoteRestored(JournalNote Note, bool FromBackup = false);
