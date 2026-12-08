using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Identity.Archiving.History;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;

namespace ForeverAtlas.Specs.Characters.Identity.Archiving.History.for_CharacterArchiveHistory;

public class when_deciding_the_undo_of_an_archiving
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch;
    static readonly CharacterDetail observed = new(character, workspace, "Juniper", "Mage", "Human", 60, "Alliance", "EU", "PvE", now, false, []);

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(new ChangeStreamId(character.Value)) with { Occurred = now, SequenceNumber = sequence };

    static readonly CharacterDetail archived = observed with { ArchivedAt = now, RetiredAt = now };

    static CharacterArchiveHistory Stored() => CharacterArchiveHistory.Reduce(new CharacterArchived(workspace), null, At(3))!;

    [Fact]
    public void should_restore_the_character_in_the_workspace_of_the_command()
    {
        var (compensation, refusal) = Stored().DecideUndo(3, workspace, archived);

        refusal.ShouldBeNull();
        ((CharacterRestored)compensation!).WorkspaceId.ShouldEqual(workspace);
    }

    [Fact]
    public void should_refuse_for_a_character_that_is_not_in_the_workspace()
    {
        var history = Stored();

        history.DecideUndo(3, workspace, null).Refusal!.Message.ShouldEqual("That character is no longer in this workspace.");
        history.DecideUndo(3, WorkspaceId.New(), archived).Refusal!.Message.ShouldEqual("That character is no longer in this workspace.");
    }

    [Fact]
    public void should_refuse_for_a_character_that_is_not_archived()
    {
        var (compensation, refusal) = Stored().DecideUndo(3, workspace, observed);

        compensation.ShouldBeNull();
        refusal!.Message.ShouldEqual("That character is not archived.");
    }
}
