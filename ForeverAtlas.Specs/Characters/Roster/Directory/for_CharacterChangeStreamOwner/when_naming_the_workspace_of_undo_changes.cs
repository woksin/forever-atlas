using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Characters.Roster.Directory.for_CharacterChangeStreamOwner;

public class when_naming_the_workspace_of_undo_changes
{
    static readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly WorkspaceId _other = WorkspaceId.New();

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    [InlineData(true, true, true)]
    public void should_belong_to_the_workspace_as_the_list_decides(bool namedHere, bool indexedHere, bool listed)
    {
        var stream = Guid.NewGuid();
        var contents = new WorkspaceContents(_workspace, false, indexedHere ? [stream] : [], []);
        var owner = namedHere ? new CharacterChangeStreamOwner(new(stream), _workspace)
            : indexedHere ? new CharacterChangeStreamOwner(new(stream), _other) : null;
        ContributedChange change = new(
            new(stream), 1, DateTimeOffset.UnixEpoch, "fixture-change", null, null, null, false, null, _ => UndoAvailability.Available);

        var named = CharacterChangeStreamOwner.Name([change], owner).Single();

        RecentChangeWindow.BelongsTo(stream, named.Workspace, _workspace, contents).ShouldEqual(listed);
    }
}
