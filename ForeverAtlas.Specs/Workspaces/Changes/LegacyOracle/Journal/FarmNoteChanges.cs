// Frozen legacy oracle (D5, D25): no new members.
using Cratis.Chronicle.Events;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.Noting;
using ForeverAtlas.Farming.Sessions.Starting;

namespace ForeverAtlas.Workspaces.Changes.Journal;

public record FarmNoteChange(int Index, FarmSessionNote Note);

internal partial record StreamChanges
{
    const string FarmNotesPart = "farm-notes";

    internal static StreamChanges? Reduce(FarmSessionStarted started, StreamChanges? current, EventContext context) =>
        started.IsSample ? current : Start(current, context, started.WorkspaceId) with { FarmOwner = started.CharacterId };

    internal static StreamChanges? Reduce(FarmSessionNoteAdded added, StreamChanges? current, EventContext context)
    {
        if (current?.WorkspaceId is null) return current;
        var note = new FarmSessionNote(context.Occurred, added.Text);
        var notes = current.FarmNotes ?? [];
        return (current with { FarmNotes = [.. notes, note] }).Record(context, RecentChangeKind.FarmSessionNoteAdded,
            FarmNotesPart, current.State, added.Text, current.FarmOwner, null, farmNote: new(notes.Length, note));
    }

    internal static StreamChanges? Reduce(FarmSessionNoteRemoved removed, StreamChanges? current, EventContext context)
    {
        if (current?.FarmNotes is not { } notes || removed.Index < 0 || removed.Index >= notes.Length) return current;
        return (current with { FarmNotes = [.. notes.Where((_, index) => index != removed.Index)] }).Record(context,
            RecentChangeKind.FarmSessionNoteRemoved, FarmNotesPart, current.State, notes[removed.Index].Text, current.FarmOwner, null);
    }
}
