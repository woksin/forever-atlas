using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.WeaponSkills.Tracking;
using ForeverAtlas.Characters.WeaponSkills.Tracking.History;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;

namespace ForeverAtlas.Specs.Characters.WeaponSkills.Tracking.History.for_TrackedWeaponTypeHistory;

public class when_deciding_the_undo_of_a_tracked_weapon_type_change
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch;
    static readonly CharacterDetail observed = new(character, workspace, "Juniper", "Mage", "Human", 60, "Alliance", "EU", "PvE", now, false, []);

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(new ChangeStreamId(character.Value)) with { Occurred = now, SequenceNumber = sequence };

    // Sequence 3 tracks Bows and 5 replaces it with Guns.
    static TrackedWeaponTypeHistory Stored()
    {
        var history = TrackedWeaponTypeHistory.Reduce(new TrackedWeaponTypeSet("Bows"), null, At(3));
        return TrackedWeaponTypeHistory.Reduce(new TrackedWeaponTypeSet("Guns"), history, At(5))!;
    }

    [Fact]
    public void should_track_the_type_the_character_tracked_before_the_change()
    {
        var (compensation, refusal) = Stored().DecideUndo(5, workspace, observed with { TrackedWeaponType = "Guns" });

        refusal.ShouldBeNull();
        ((TrackedWeaponTypeSet)compensation!).WeaponType.ShouldEqual("Bows");
    }

    [Fact]
    public void should_stop_tracking_when_the_change_tracked_the_first_type()
    {
        var history = TrackedWeaponTypeHistory.Reduce(new TrackedWeaponTypeSet("Bows"), null, At(3))!;

        var (compensation, refusal) = history.DecideUndo(3, workspace, observed with { TrackedWeaponType = "Bows" });

        refusal.ShouldBeNull();
        ((TrackedWeaponTypeSet)compensation!).WeaponType.ShouldBeNull();
    }

    [Fact]
    public void should_refuse_for_a_retired_character()
    {
        var (compensation, refusal) = Stored().DecideUndo(5, workspace, observed with { TrackedWeaponType = "Guns", RetiredAt = now });

        compensation.ShouldBeNull();
        refusal!.Message.ShouldEqual("That character is archived or linked to another. Restore it first.");
    }

    [Fact]
    public void should_refuse_when_the_tracked_type_is_no_longer_as_the_change_left_it()
    {
        var (compensation, refusal) = Stored().DecideUndo(5, workspace, observed with { TrackedWeaponType = "Staves" });

        compensation.ShouldBeNull();
        refusal!.Message.ShouldEqual("The tracked weapon type is no longer as this change left it.");
    }
}
