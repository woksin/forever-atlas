namespace ForeverAtlas.Farming.Sessions.Noting;

/// <summary>Removes the note at the specified index of the authored notes as left by the original change.</summary>
[EventType("farm-session-note-removed")]
public record FarmSessionNoteRemoved(int Index);
