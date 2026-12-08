using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.Roster.Roles.History;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;

namespace ForeverAtlas.Specs.Characters.Roster.Roles.History.for_CharacterRolesHistory;

public class when_deciding_the_undo_of_a_role_change
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch;
    static readonly CharacterDetail observed = new(character, workspace, "Juniper", "Mage", "Human", 60, "Alliance", "EU", "PvE", now, false, []);

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(new ChangeStreamId(character.Value)) with { Occurred = now, SequenceNumber = sequence };

    // Sequence 3 sets Main and 5 replaces it with Banker.
    static CharacterRolesHistory Stored()
    {
        var history = CharacterRolesHistory.Reduce(new CharacterRolesSet([CharacterRole.Main]), null, At(3));
        return CharacterRolesHistory.Reduce(new CharacterRolesSet([CharacterRole.Banker]), history, At(5))!;
    }

    [Fact]
    public void should_set_the_roles_the_character_had_before_the_change()
    {
        var (compensation, refusal) = Stored().DecideUndo(5, workspace, observed with { Roles = [CharacterRole.Banker] });

        refusal.ShouldBeNull();
        ((CharacterRolesSet)compensation!).Roles.SequenceEqual([CharacterRole.Main]).ShouldBeTrue();
    }

    [Fact]
    public void should_refuse_for_a_retired_character()
    {
        var (compensation, refusal) = Stored().DecideUndo(5, workspace, observed with { Roles = [CharacterRole.Banker], RetiredAt = now });

        compensation.ShouldBeNull();
        refusal!.Message.ShouldEqual("That character is archived or linked to another. Restore it first.");
    }

    [Fact]
    public void should_refuse_for_a_character_of_another_workspace()
    {
        var (compensation, refusal) = Stored().DecideUndo(5, WorkspaceId.New(), observed with { Roles = [CharacterRole.Banker] });

        compensation.ShouldBeNull();
        refusal!.Message.ShouldEqual("That character is archived or linked to another. Restore it first.");
    }

    [Fact]
    public void should_refuse_when_the_roles_are_no_longer_as_the_change_left_them()
    {
        var (compensation, refusal) = Stored().DecideUndo(5, workspace, observed with { Roles = [CharacterRole.Farmer] });

        compensation.ShouldBeNull();
        refusal!.Message.ShouldEqual("The roles of that character are no longer as this change left them.");
    }
}
