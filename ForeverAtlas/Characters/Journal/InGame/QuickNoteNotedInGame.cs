using Cratis.Chronicle.Events.Constraints;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.Journal.InGame;

// The workspace journal owns this stream. The receipt id survives later edits and deletion.
[OwnedBy(EventOwnership.ViaSource)]
[EventType("quick-note-noted-in-game")]
public record QuickNoteNotedInGame(
    [property: Unique("quick-note-imported-once", Mode = UniqueConstraintMode.PerValue)] JournalNoteId Id,
    CharacterId CharacterId, JournalNoteText Text, QuickNoteZone? Zone, DateTimeOffset NotedAt, QuickNoteSourceKey SourceKey);
