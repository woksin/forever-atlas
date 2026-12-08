using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.WeaponSkills.Tracking;
using ForeverAtlas.Characters.WeaponSkills.Tracking.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Characters.WeaponSkills.Tracking.Backup.for_TrackedWeaponTypesSection;

public class when_restoring_tracked_weapon_types : Specification
{
    const string Suffix = "is not something Forever Atlas would have exported, so nothing was imported.";
    static readonly Guid Entered = new("22222222-0000-4000-8000-000000000001");
    static readonly Guid Missing = new("22222222-0000-4000-8000-000000000002");
    static readonly Guid Retired = new("22222222-0000-4000-8000-000000000003");
    static readonly CharacterId Landed = CharacterId.New();
    static readonly CharacterId Archived = CharacterId.New();

    readonly TrackedWeaponTypesSection _section = new(null!);
    BackupSectionPlan _plan = null!;

    static BackupRestoreContext Context() => new()
    {
        Workspace = WorkspaceId.New(),
        Character = _ => null,
        Entered = id => id == Entered ? Landed : id == Retired ? Archived : null,
        IsRetiredHere = id => id == Archived
    };

    void Because() => _plan = _section.Restore(JsonDocument.Parse($$"""
        [{"characterId":"{{Entered:D}}","weaponType":"  Two-Handed Swords "},{"characterId":"{{Missing:D}}","weaponType":"Bows"},{"characterId":"{{Retired:D}}","weaponType":"Staves"}]
        """).RootElement, Context());

    [Fact]
    public void should_set_the_trimmed_weapon_type_of_the_entered_character_only() =>
        _plan.Events.Select(entry => (entry.EventSourceId.Value, ((TrackedWeaponTypeSet)entry.Event).WeaponType))
            .ShouldEqualInOrder((Landed.Value.ToString(), "Two-Handed Swords"));

    [Fact]
    public void should_report_the_entries_restored_and_left_out() =>
        _plan.Summaries!.Select(row => (row.Section, row.Restored, row.Skipped)).ShouldEqualInOrder(("trackedWeaponTypes", 1, 2));

    [Fact]
    public void should_warn_once_for_each_entry_left_out() =>
        _plan.Warnings[WorkspaceImportWarnings.TrackedWeaponTypeCharacterUnavailable].ShouldEqual(2);

    [Theory]
    [InlineData("""[{"characterId":"22222222-0000-4000-8000-000000000001","weaponType":"  "}]""")]
    [InlineData("""[{"characterId":"22222222-0000-4000-8000-000000000001","weaponType":"Bows"},{"characterId":"22222222-0000-4000-8000-000000000001","weaponType":"Staves"}]""")]
    public void should_refuse_invalid_entries_with_the_legacy_texts(string entries)
    {
        var value = JsonDocument.Parse(entries).RootElement;
        new[]
        {
            _section.Validate(value, BackupValidationPhase.Typed),
            _section.Restore(value, Context()).Refusal
        }.ShouldEqualInOrder("The file contains invalid or duplicate tracked weapon types.", "The tracked weapon types section " + Suffix);
    }
}
