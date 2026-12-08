using System.Text.Json;
using ForeverAtlas.Ledger.Gdkp.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Ledger.Gdkp.Backup.for_GdkpCashSection;

public class when_a_gdkp_cash_row_is_not_something_the_screens_could_have_saved : Specification
{
    const string Id = "0d0d0d0d-0000-4000-8000-0000000000a1";
    readonly GdkpCashSection _section = new(null!);

    BackupSectionPlan Restore(string json) =>
        _section.Restore(JsonDocument.Parse(json).RootElement, BackupRestoreContext.FromResolver(WorkspaceId.New(), _ => null));

    [Theory]
    [InlineData("""[{"id":"0d0d0d0d-0000-4000-8000-0000000000a1","characterId":null,"raid":"","raidDate":"2024-05-01","direction":0,"copper":1}]""")]
    [InlineData("""[{"id":"0d0d0d0d-0000-4000-8000-0000000000a1","characterId":null,"raid":"Raid","raidDate":"2024-13-01","direction":0,"copper":1}]""")]
    [InlineData("""[{"id":"0d0d0d0d-0000-4000-8000-0000000000a1","characterId":null,"raid":"Raid","raidDate":"2024-05-01","direction":0,"copper":0}]""")]
    [InlineData("""[{"id":"0d0d0d0d-0000-4000-8000-0000000000a1","characterId":null,"raid":"Raid","raidDate":"2024-05-01","direction":7,"copper":1}]""")]
    [InlineData("""[null]""")]
    [InlineData("""[{"id":"0d0d0d0d-0000-4000-8000-0000000000a1","characterId":null,"raid":"Raid","raidDate":"2024-05-01","direction":0,"copper":1},{"id":"0d0d0d0d-0000-4000-8000-0000000000a1","characterId":null,"raid":"Raid","raidDate":"2024-05-01","direction":0,"copper":1}]""")]
    public void should_refuse_the_entry(string json) =>
        Restore(json).Refusal.ShouldEqual("A GDKP cash entry is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact]
    public void should_refuse_a_section_over_the_cap()
    {
        var row = $$"""{"id":"{{Guid.NewGuid()}}","characterId":null,"raid":"Raid","raidDate":"2024-05-01","direction":0,"copper":1}""";
        var json = "[" + string.Join(',', Enumerable.Repeat(row, ForeverAtlas.Workspaces.Workspace.Import.WorkspaceImportLimits.MaxGdkpCash + 1)) + "]";
        Restore(json).Refusal.ShouldEqual("The GDKP cash section is not something Forever Atlas would have exported, so nothing was imported.");
    }

    [Fact]
    public void should_make_a_non_object_row_unreadable() =>
        (Catch.Exception(() => _section.Bind(JsonDocument.Parse("[5]").RootElement, JsonSerializerOptions.Web)) is JsonException).ShouldBeTrue();
}
