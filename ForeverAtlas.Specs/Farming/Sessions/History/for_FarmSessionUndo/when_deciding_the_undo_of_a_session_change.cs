using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Routes.LinkingSession;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.History;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.Noting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Farming.Sessions.History.for_FarmSessionUndo;

public class when_deciding_the_undo_of_a_session_change
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = CharacterId.New();
    static readonly FarmSessionId sessionId = FarmSessionId.New();
    static readonly Guid earlier = Guid.NewGuid();
    static readonly Guid later = Guid.NewGuid();
    static readonly FarmSessionNote note = new(DateTimeOffset.UnixEpoch, "second");
    static readonly WorkspaceContents contents = new(workspace, false, [character.Value], []);

    public static TheoryData<string, FarmSession?, WorkspaceContents, Guid[]> Refusals => new()
    {
        { "the session is gone", null, contents, [earlier, later] },
        { "the link is no longer the one the change left", Session(earlier), contents, [earlier, later] },
        { "the earlier version is gone", Session(later), contents, [later] },
        { "the session's character left the workspace", Session(later), new(workspace, false, [], []), [earlier, later] },
        { "the session belongs to another workspace", Session(later) with { WorkspaceId = WorkspaceId.New() }, contents, [earlier, later] },
        { "the session is a sample", Session(later) with { IsSample = true }, contents, [earlier, later] }
    };

    static FarmSession Session(Guid? linked = null, params FarmSessionNote[] notes) =>
        new(sessionId, workspace, character, null, FarmSessionSource.Manual, FarmSessionState.Ended,
            DateTimeOffset.UnixEpoch, null, null, 0, [], [], notes) { AuthoredRouteVersionId = linked };

    static FarmSessionEntry NoteAdded(int index) =>
        new(4, DateTimeOffset.UnixEpoch, FarmSessionChangeKind.NoteAdded, character, new FarmSessionNoteText(note.Text), new(index, note));

    static FarmSessionEntry Linked(Guid? before, Guid? after) =>
        new(4, DateTimeOffset.UnixEpoch, FarmSessionChangeKind.RouteLinked, character,
            Link: new(before is { } from ? new FarmRouteVersionId(from) : null, after is { } to ? new FarmRouteVersionId(to) : null));

    static Func<Task<AuthoredFarmRouteBook?>> Routes(params Guid[] versions) => () => Task.FromResult<AuthoredFarmRouteBook?>(
        new(workspace, [new(Guid.NewGuid(), versions.LastOrDefault(), [.. versions.Select(version => new FarmRouteVersion(version, null!))])]));

    [Fact]
    public async Task should_remove_the_note_when_it_is_still_where_the_change_put_it()
    {
        var (compensation, problem) = await FarmSessionUndo.Decide(
            contents, NoteAdded(1), Session(null, new FarmSessionNote(DateTimeOffset.UnixEpoch, "first"), note), Routes());

        problem.ShouldBeNull();
        compensation.ShouldEqual(new FarmSessionNoteRemoved(1));
    }

    [Fact]
    public async Task should_refuse_when_another_note_is_where_the_change_put_its_note()
    {
        var (compensation, problem) = await FarmSessionUndo.Decide(contents, NoteAdded(1), Session(null, note), Routes());

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }

    [Fact]
    public async Task should_link_the_earlier_version_back_when_the_link_is_as_the_change_left_it()
    {
        var (compensation, problem) = await FarmSessionUndo.Decide(contents, Linked(earlier, later), Session(later), Routes(earlier, later));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new FarmSessionRouteVersionLinked(earlier));
    }

    [Fact]
    public async Task should_unlink_when_the_change_made_the_first_link()
    {
        var (compensation, problem) = await FarmSessionUndo.Decide(contents, Linked(null, later), Session(later), Routes());

        problem.ShouldBeNull();
        compensation.ShouldEqual(new FarmSessionRouteVersionLinked(null));
    }

    // The first member names the case in the runner's output.
    [Theory]
    [MemberData(nameof(Refusals))]
    public async Task should_refuse_linking_back_when(string reason, FarmSession? session, WorkspaceContents workspaceContents, Guid[] versions)
    {
        var (compensation, problem) = await FarmSessionUndo.Decide(workspaceContents, Linked(earlier, later), session, Routes(versions));

        reason.ShouldNotBeNull();
        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }
}
