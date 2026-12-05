using System.Text.Json;
using ForeverAtlas.Advisor.Chat.Evidence;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Specs.Advisor.Chat.Evidence;

public class when_preparing_provider_observations : Specification
{
    [Fact]
    public void should_send_characters_as_document_local_aliases_without_import_labels_or_identifiers()
    {
        var id = Guid.NewGuid();
        const string name = "PrivateCharacter";
        const string label = "mail body and guild notes";
        var now = DateTimeOffset.UnixEpoch;
        var section = new SectionObservation("Complete", now);
        var roster = new ToolPage<CharacterObservation>(label, [new(id, name, 42, now, false, section, section, section)], null, false);
        var inventories = new ToolPage<InventoryObservation>(label, [new(id, name, section, section, false)], null, false);
        var imports = new ToolPage<ImportObservation>(label, [new(id, label, now, now, 2, false)], null, false);
        var projected = new[] { AdvisorEvidence.ForProvider(roster), AdvisorEvidence.ForProvider(inventories), AdvisorEvidence.ForProvider(imports) };
        var exported = JsonSerializer.SerializeToElement(projected, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        exported[0].GetProperty("items")[0].GetProperty("character").GetInt32().ShouldEqual(1);
        exported[0].GetProperty("items")[0].GetProperty("level").GetInt32().ShouldEqual(42);
        exported[2].GetProperty("items")[0].GetProperty("characterCount").GetInt32().ShouldEqual(2);
        Assert.DoesNotContain(id.ToString(), exported.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain(name, exported.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain(label, exported.GetRawText(), StringComparison.Ordinal);
    }
}
