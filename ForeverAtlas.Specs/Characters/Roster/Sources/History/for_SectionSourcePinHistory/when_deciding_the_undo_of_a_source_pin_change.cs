using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster;
using ForeverAtlas.Characters.Roster.Sources.History;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;

namespace ForeverAtlas.Specs.Characters.Roster.Sources.History.for_SectionSourcePinHistory;

public class when_deciding_the_undo_of_a_source_pin_change
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch;
    static readonly CharacterDetail observed = new(character, workspace, "Juniper", "Mage", "Human", 60, "Alliance", "EU", "PvE", now, false, []);

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(new ChangeStreamId(character.Value)) with { Occurred = now, SequenceNumber = sequence };

    static readonly SectionSourcePreferenceSet pinAddon = new(SourcedSection.Gold, "addon");
    static readonly SectionSourcePreferenceSet pinBagsync = new(SourcedSection.Gold, "bagsync");

    // Sequence 3 pins gold to the addon and 5 pins it to bagsync.
    static SectionSourcePinHistory Stored()
    {
        var history = SectionSourcePinHistory.Reduce(pinAddon, null, At(3));
        return SectionSourcePinHistory.Reduce(pinBagsync, history, At(5))!;
    }

    static CharacterDetail Pinned(params SectionSourcePreferenceSet[] pins) =>
        pins.Aggregate(observed, (detail, pin) => CharacterDetail.Reduce(pin, detail)!);

    [Fact]
    public void should_pin_the_source_the_section_had_before_the_change()
    {
        var (compensation, refusal) = Stored().DecideUndo(5, workspace, Pinned(pinAddon, pinBagsync));

        refusal.ShouldBeNull();
        var restored = (SectionSourcePreferenceSet)compensation!;
        restored.Section.ShouldEqual(SourcedSection.Gold);
        restored.Source.ShouldEqual("addon");
    }

    [Fact]
    public void should_refuse_for_a_retired_character()
    {
        var (compensation, refusal) = Stored().DecideUndo(5, workspace, Pinned(pinAddon, pinBagsync) with { RetiredAt = now });

        compensation.ShouldBeNull();
        refusal!.Message.ShouldEqual("That character is archived or linked to another. Restore it first.");
    }

    [Fact]
    public void should_refuse_when_the_pin_is_no_longer_as_the_change_left_it()
    {
        var (compensation, refusal) = Stored().DecideUndo(5, workspace, Pinned(pinAddon));

        compensation.ShouldBeNull();
        refusal!.Message.ShouldEqual("The source pin is no longer as this change left it.");
    }
}
