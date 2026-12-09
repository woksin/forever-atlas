using System.Text.Json;
using ForeverAtlas.Inventory.MailRouting.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Inventory.MailRouting.Backup.for_MailRoutingRulesSection;

public class when_a_rule_is_not_something_the_screens_could_have_saved : Specification
{
    const string Suffix = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string Rule = """{"id":"1a1a1a1a-0000-4000-8000-000000000001","name":"Herbs","match":0,"itemIds":[13463],"destinationId":"0b0b0b0b-0000-4000-8000-000000000001","keepOnSource":0,"priority":10,"definedAt":"2031-05-04T00:00:00+00:00"}""";

    static string? Refusal(string rules) => new MailRoutingRulesSection(null!).Restore(JsonDocument.Parse(rules).RootElement,
        new BackupRestoreContext { Character = _ => null, Workspace = WorkspaceId.New() }).Refusal;

    [Theory]
    [InlineData("[null]")]
    [InlineData("[" + Rule + "," + Rule + "]")]
    [InlineData("""[{"id":"00000000-0000-0000-0000-000000000000","name":"Herbs","match":0,"itemIds":[13463],"destinationId":"0b0b0b0b-0000-4000-8000-000000000001","keepOnSource":0,"priority":10,"definedAt":"2031-05-04T00:00:00+00:00"}]""")]
    public void should_refuse_the_rule_with_the_legacy_text(string rules) => Refusal(rules).ShouldEqual("A mail routing rule " + Suffix);

    [Fact]
    public void should_name_the_rule_when_its_destination_is_empty() =>
        Refusal("""[{"id":"1a1a1a1a-0000-4000-8000-000000000001","name":"Herbs","match":0,"itemIds":[13463],"destinationId":"00000000-0000-0000-0000-000000000000","keepOnSource":0,"priority":10,"definedAt":"2031-05-04T00:00:00+00:00"}]""")
            .ShouldEqual("The mail routing rule \"Herbs\" " + Suffix);
}
