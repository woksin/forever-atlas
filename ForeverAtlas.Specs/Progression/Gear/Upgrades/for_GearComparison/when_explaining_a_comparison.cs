using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Localization;
using ForeverAtlas.Progression;
using ForeverAtlas.Progression.Gear.Upgrades;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Progression.Gear.Upgrades.for_GearComparison;

public class when_explaining_a_comparison : Specification
{
    const int Head = 1;
    const int LevelLockedCowl = 9900001;

    static CharacterDetail Character(int? level) => new(
        CharacterId.New(), WorkspaceId.New(), "Juniper", "Mage", "Human", level, "Alliance", "EU", "PvE", DateTimeOffset.UnixEpoch, false, [],
        Equipment: new EquipmentSection(SectionCompleteness.Partial, DateTimeOffset.UnixEpoch, []));

    static UpgradeCandidates Compare(int? level) => GearComparison.Build(new CharacterFacts(Character(level), null, null, null, null, null), [], null);

    static EvidenceNote LevelNote(int? level) => Compare(level).Slots.Single(slot => slot.Slot == Head)
        .Candidates.Single(candidate => candidate.Item.Value == LevelLockedCowl)
        .NotRecommendedReasons.Single(note => note.Key.StartsWith("gear.level-required", StringComparison.Ordinal));

    [Fact]
    public void should_keep_the_english_warning_for_partly_observed_equipment()
    {
        var note = Compare(20).Blocking.First();

        note.Key.ShouldEqual("gear.equipment-partly-observed");
        note.Text.ShouldEqual("Equipment was only partly observed; a slot shown as empty may not be empty.");
    }

    [Theory]
    [InlineData(20, "gear.level-required", "Requires level 32; observed level is 20.", "32,20")]
    [InlineData(null, "gear.level-required-unobserved", "Requires level 32; the character's level was not observed.", "32")]
    public void should_explain_the_level_requirement_from_what_was_observed(int? level, string key, string text, string values)
    {
        var note = LevelNote(level);

        note.Key.ShouldEqual(key);
        note.Text.ShouldEqual(text);
        string.Join(',', note.Values).ShouldEqual(values);
    }
}
