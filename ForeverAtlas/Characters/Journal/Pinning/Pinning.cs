using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.Journal.Pinning;

[Command]
public record PinJournalNote(WorkspaceId WorkspaceId, JournalNoteId NoteId, bool Pinned) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<JournalNotePinChanged>, ValidationResult> Handle(WorkspaceContents? workspace, JournalNoteBook? book)
    {
        var note = book?.Find(NoteId);
        if (workspace is not { IsDeleted: false } || note is null)
            return ValidationResult.Error("That journal note is no longer in this workspace.", [nameof(NoteId)], reasonDetail: "missing");
        return Result<IEnumerable<JournalNotePinChanged>, ValidationResult>.Success((note.PinnedAt is not null) == Pinned ? [] : [new(NoteId, Pinned)]);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("character-journal-note-pin-changed")]
public record JournalNotePinChanged(JournalNoteId Id, bool Pinned);
