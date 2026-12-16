using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Deleting;
using ForeverAtlas.Characters.Journal.Editing;
using ForeverAtlas.Characters.Journal.InGame;
using ForeverAtlas.Characters.Journal.Pinning;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Journal.Listing;

public record JournalNote(JournalNoteId Id, CharacterId CharacterId, JournalNoteDetails Details,
    DateTimeOffset CreatedAt, DateTimeOffset? EditedAt = null, DateTimeOffset? PinnedAt = null, InGameJournalNote? InGame = null)
{
    internal static bool Same(JournalNote? first, JournalNote? second) => first is null || second is null
        ? first is null && second is null
        : first.Id == second.Id && first.CharacterId == second.CharacterId && first.CreatedAt == second.CreatedAt &&
            first.EditedAt == second.EditedAt && first.PinnedAt == second.PinnedAt && first.InGame == second.InGame && first.Details.Matches(second.Details);
}

/// <summary>A private, bounded book keyed by its owning workspace.</summary>
[ReadModel]
public record JournalNoteBook(WorkspaceId Id, JournalNote[] Notes)
{
    public const int MaximumNotes = 500;

    public static JournalNoteBook Reduce(JournalNoteAdded added, JournalNoteBook? current, EventContext context) =>
        Put(new(added.Id, added.CharacterId, added.Details, context.Occurred), current, context);

    public static JournalNoteBook Reduce(QuickNoteNotedInGame noted, JournalNoteBook? current, EventContext context) =>
        Put(new(noted.Id, noted.CharacterId, new(noted.Text, [], null, null), context.Occurred, InGame: new(noted.NotedAt, noted.Zone, noted.SourceKey)), current, context);

    public static JournalNoteBook? Reduce(JournalNoteEdited edited, JournalNoteBook? current, EventContext context) =>
        current?.Find(edited.Id) is { } note ? Put(note with { Details = edited.Details, EditedAt = context.Occurred }, current, context) : current;

    public static JournalNoteBook? Reduce(JournalNotePinChanged changed, JournalNoteBook? current, EventContext context) =>
        current?.Find(changed.Id) is { } note ? Put(note with { PinnedAt = changed.Pinned ? context.Occurred : null }, current, context) : current;

    public static JournalNoteBook? Reduce(JournalNoteDeleted deleted, JournalNoteBook? current) =>
        current is null ? null : current with { Notes = [.. current.Notes.Where(note => note.Id != deleted.Id)] };

    public static JournalNoteBook Reduce(JournalNoteRestored restored, JournalNoteBook? current, EventContext context) =>
        Put(restored.Note, current, context);

    public static JournalNoteBook? Reduce(WorkspaceDeleted deleted, JournalNoteBook? current) => null;

    internal JournalNote? Find(JournalNoteId id) => Notes.FirstOrDefault(note => note.Id == id);

    static JournalNoteBook Put(JournalNote note, JournalNoteBook? current, EventContext context) =>
        new(current?.Id ?? new(Guid.Parse(context.EventSourceId.Value)),
            [.. (current?.Notes ?? []).Where(existing => existing.Id != note.Id), note]);

    public static ISubject<IEnumerable<JournalNoteBook>> JournalNotesInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        Observable.CombineLatest(
            models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId),
            models.Observe<JournalNoteBook>(book => book.Id == workspaceId),
            (workspaces, books) => Read(workspaces.FirstOrDefault(), books.FirstOrDefault()))
            .AsLiveQuery();

    static IEnumerable<JournalNoteBook> Read(WorkspaceContents? workspace, JournalNoteBook? book)
    {
        if (workspace is not { IsDeleted: false }) yield break;
        yield return new(workspace.Id, book?.Notes ?? []);
    }
}
