// Frozen legacy oracle (D5, D25): no new members.
using Cratis.Chronicle.Events;
using ForeverAtlas.Progression.EncounterPrep;
using ForeverAtlas.Progression.EncounterPrep.Listing;
using ForeverAtlas.Progression.EncounterPrep.Removing;
using ForeverAtlas.Progression.EncounterPrep.Saving;

namespace ForeverAtlas.Workspaces.Changes.Journal;

public record EncounterPrepChange(EncounterPrepKey Key, EncounterPrepNote? Before, EncounterPrepNote? After);

internal partial record StreamChanges
{
    public EncounterPrepBook? EncounterNotes { get; init; }

    internal static StreamChanges Reduce(EncounterPrepNoteSaved saved, StreamChanges? current, EventContext context) =>
        EncounterPrepChanged(Start(current, context, saved.WorkspaceId), context, saved.Note.Key,
            EncounterPrepBook.Reduce(saved, current?.EncounterNotes), RecentChangeKind.EncounterPrepNoteSaved);

    internal static StreamChanges Reduce(EncounterPrepNoteRemoved removed, StreamChanges? current, EventContext context) =>
        EncounterPrepChanged(Start(current, context, removed.WorkspaceId), context, removed.Key,
            EncounterPrepBook.Reduce(removed, current?.EncounterNotes), RecentChangeKind.EncounterPrepNoteRemoved);

    static StreamChanges EncounterPrepChanged(StreamChanges current, EventContext context, EncounterPrepKey key, EncounterPrepBook? book, RecentChangeKind kind) =>
        (current with { EncounterNotes = book }).Record(context, kind, $"encounter-prep:{key.Id()}", current.State,
            $"{key.Instance} · {key.Boss} · {key.Build}", null, null, encounterPrep: new(key, current.EncounterNotes?.Find(key), book?.Find(key)));
}
