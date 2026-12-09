using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.Journal.Deleting;

[Command]
public record DeleteJournalNote(WorkspaceId WorkspaceId, JournalNoteId NoteId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<JournalNoteDeleted, ValidationResult> Handle(WorkspaceContents? workspace, JournalNoteBook? book) =>
        workspace is { IsDeleted: false } && book?.Find(NoteId) is not null
            ? new JournalNoteDeleted(NoteId)
            : ValidationResult.Error("That journal note is no longer in this workspace.", [nameof(NoteId)], reasonDetail: "missing");
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("character-journal-note-deleted")]
public record JournalNoteDeleted(JournalNoteId Id);
