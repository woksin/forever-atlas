using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_RecentChangeWindow.given;

public class a_workspace_with_streams : Specification
{
    protected static readonly DateTimeOffset Now = new(2030, 1, 10, 12, 0, 0, TimeSpan.Zero);
    protected readonly WorkspaceId workspace = WorkspaceId.New();
    protected readonly CharacterId character = CharacterId.New();
    protected WorkspaceContents contents = null!;

    void Establish() => contents = new(workspace, false, [character.Value], []);

    /// <summary>A legacy journal of Leveling target changes on the workspace stream, one entry per sequence number.</summary>
    private protected StreamChanges LegacyJournal(params ulong[] sequenceNumbers)
    {
        StreamChanges? journal = null;
        foreach (var sequence in sequenceNumbers)
        {
            var context = EventContext.EmptyWithEventSourceId(workspace) with { Occurred = Now.AddMinutes(-1), SequenceNumber = sequence };
            journal = StreamChanges.Reduce(new LevelingTargetSet(workspace, new(character, (int)sequence, "2031-06-01")), journal, context);
        }

        return journal!;
    }

    /// <summary>A legacy workspace journal of wanted items added for the character, one entry per sequence number; the item is the sequence number.</summary>
    private protected RecentChanges WorkspaceJournal(params ulong[] sequenceNumbers)
    {
        RecentChanges? journal = null;
        foreach (var sequence in sequenceNumbers)
        {
            var context = EventContext.EmptyWithEventSourceId(workspace) with { Occurred = Now.AddMinutes(-1), SequenceNumber = sequence };
            journal = RecentChanges.Reduce(new WantedItemSet(character, (int)sequence, null, null), journal, context);
        }

        return journal!;
    }

    /// <summary>A change a source contributes in the workspace lane, on the workspace stream.</summary>
    protected ContributedChange OnWorkspace(
        long id, RecentChangeKind? legacyKind = null, RecentChangeRowDetails? details = null, IReadOnlyCollection<string>? touches = null) =>
        new(new(workspace.Value), id, Now.AddMinutes(-1), "key", character, null, null, false, null, _ => UndoAvailability.Available, legacyKind,
            Details: details, Lane: RecentChangeLane.Workspace, Touches: touches);

    protected ContributedChange Contributed(
        ChangeStreamId stream, long id, WorkspaceId? named = null, RecentChangeKind? legacyKind = null, Guid? bulkGroup = null) =>
        new(stream, id, Now.AddMinutes(-1), "key", character, null, null, false, null, _ => UndoAvailability.Available, legacyKind, null, bulkGroup, named);
}
