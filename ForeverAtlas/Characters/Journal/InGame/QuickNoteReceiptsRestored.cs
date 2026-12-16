using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.Journal.InGame;

/// <summary>Source receipts already recorded in the private journal before the workspace was restored.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("quick-note-receipts-restored")]
public record QuickNoteReceiptsRestored(QuickNoteSourceKey[] SourceKeys);
