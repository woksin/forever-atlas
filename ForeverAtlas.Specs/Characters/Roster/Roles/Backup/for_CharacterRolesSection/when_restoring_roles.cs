using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.Roster.Roles.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Characters.Roster.Roles.Backup.for_CharacterRolesSection;

public class when_restoring_roles : Specification
{
    const string Suffix = "is not something Forever Atlas would have exported, so nothing was imported.";
    static readonly Guid Entered = new("11111111-0000-4000-8000-000000000001");
    static readonly Guid Missing = new("11111111-0000-4000-8000-000000000002");
    static readonly Guid Retired = new("11111111-0000-4000-8000-000000000003");
    static readonly CharacterId Landed = CharacterId.New();
    static readonly CharacterId Archived = CharacterId.New();

    readonly CharacterRolesSection _section = new(null!);
    BackupSectionPlan _plan = null!;

    static BackupRestoreContext Context() => new()
    {
        Json = BackupJson.Options,
        Workspace = WorkspaceId.New(),
        Character = _ => null,
        Entered = id => id == Entered ? Landed : id == Retired ? Archived : null,
        IsRetiredHere = id => id == Archived
    };

    static BackupSectionPlan Restore(string json) => new CharacterRolesSection(null!).Restore(JsonDocument.Parse(json).RootElement, Context());

    void Because() => _plan = _section.Restore(JsonDocument.Parse($$"""
        [{"characterId":"{{Entered:D}}","roles":["Farmer","Main"]},{"characterId":"{{Missing:D}}","roles":["Banker"]},{"characterId":"{{Retired:D}}","roles":["Crafter"]}]
        """).RootElement, Context());

    [Fact]
    public void should_set_the_ordered_roles_of_the_entered_character_only() =>
        _plan.Events.Select(entry => (entry.EventSourceId.Value, string.Join(",", ((CharacterRolesSet)entry.Event).Roles)))
            .ShouldEqualInOrder((Landed.Value.ToString(), "Main,Farmer"));

    [Fact]
    public void should_report_the_characters_restored_and_left_out() =>
        _plan.Summaries!.Select(row => (row.Section, row.Restored, row.Skipped)).ShouldEqualInOrder(("characterRoles", 1, 2));

    [Fact]
    public void should_warn_once_per_character_by_reason() =>
        _plan.Warnings.OrderBy(pair => pair.Key).Select(pair => (pair.Key, pair.Value)).ShouldEqualInOrder(
            (WorkspaceImportWarnings.CharacterRolesCharacterNotFound, 1), (WorkspaceImportWarnings.CharacterRolesCharacterRetired, 1));

    [Theory]
    [InlineData("""[{"characterId":"11111111-0000-4000-8000-000000000001","roles":[]}]""")]
    [InlineData("""[{"characterId":"00000000-0000-0000-0000-000000000000","roles":["Main"]}]""")]
    [InlineData("""[{"characterId":"11111111-0000-4000-8000-000000000001","roles":["Main","Main"]}]""")]
    [InlineData("""[{"characterId":"11111111-0000-4000-8000-000000000001","roles":["Main"]},{"characterId":"11111111-0000-4000-8000-000000000001","roles":["Banker"]}]""")]
    [InlineData("[null]")]
    public void should_refuse_invalid_assignments_with_the_legacy_text(string entries) =>
        Restore(entries).Refusal.ShouldEqual("The character roles section " + Suffix);

    [Fact]
    public void should_report_no_row_for_an_empty_array() => Restore("[]").Summaries!.ShouldBeEmpty();
}
