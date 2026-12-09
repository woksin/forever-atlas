using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Sessions.Noting;

/// <summary>Removes the note at the specified index of the authored notes as left by the original change.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-session-note-removed")]
public record FarmSessionNoteRemoved(int Index);
