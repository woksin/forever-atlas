using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.Profile.History;
using ForeverAtlas.Inventory.Restock.Undoing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Inventory.Restock.Profile.History.for_RestockProfileUndo;

public class when_deciding_the_undo_of_a_profile_save
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = CharacterId.New();
    static readonly DateTimeOffset savedAt = DateTimeOffset.UnixEpoch.AddHours(1);
    static readonly RestockTarget[] earlier = [new(2589, "Linen Cloth", 20, null)];
    static readonly SavedRestockProfile current = new(character, [new(2589, "Linen Cloth", 40, "raid")], savedAt.AddHours(1));

    static WorkspaceContents Workspace(bool indexed) => new(workspace, false, indexed ? [character.Value] : [], []);

    static Func<Guid, Task<CharacterDetail?>> Character(bool stored) => id => Task.FromResult(stored
        ? new CharacterDetail(id, workspace, new("Alt"), null, null, null, null, new("eu"), new("forever"), DateTimeOffset.UnixEpoch, false, [])
        : null);

    [Theory]
    [InlineData(true)] // The save replaced an earlier profile.
    [InlineData(false)] // The save was the first one, so the undo removes the profile.
    public async Task should_put_back_what_the_profile_held_before_the_save(bool hadProfile)
    {
        var before = hadProfile ? new SavedRestockProfile(character, earlier, savedAt) : null;

        var (compensation, problem) = await RestockProfileUndo.Decide(workspace, Workspace(true), before, current, Character(true));

        problem.ShouldBeNull();
        compensation!.WorkspaceId.ShouldEqual(workspace);
        compensation.CharacterId.ShouldEqual(character);
        compensation.Items.SequenceEqual(hadProfile ? earlier : []).ShouldBeTrue();
        compensation.SavedAt.ShouldEqual(hadProfile ? savedAt : null);
    }

    [Theory]
    [InlineData(false, true)] // The workspace no longer indexes the character.
    [InlineData(true, false)] // The character is indexed but no longer stored.
    public async Task should_refuse_when_the_character_left_the_workspace(bool indexed, bool stored)
    {
        var (compensation, problem) = await RestockProfileUndo.Decide(workspace, Workspace(indexed), null, current, Character(stored));

        compensation.ShouldBeNull();
        problem.ShouldEqual("The character of this restock profile is no longer in this workspace.");
    }

    [Fact]
    public async Task should_refuse_when_the_stream_holds_no_profile()
    {
        var (compensation, problem) = await RestockProfileUndo.Decide(workspace, Workspace(true), null, null, Character(true));

        compensation.ShouldBeNull();
        problem.ShouldEqual("That change cannot be undone.");
    }
}
