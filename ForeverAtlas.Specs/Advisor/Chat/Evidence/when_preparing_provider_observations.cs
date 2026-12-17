using System.Text.Json;
using ForeverAtlas.Advisor.Chat.Evidence;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Specs.Advisor.Chat.Evidence;

public class when_preparing_provider_observations : Specification
{
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);
    const string Name = "PrivateCharacter";
    const string Label = "mail body and guild notes";

    Guid _character;
    Guid _batch;
    ToolPage<CharacterObservation> _roster = new(Label, [], null, false);
    ToolPage<InventoryObservation> _inventories = new(Label, [], null, false);
    ToolPage<ImportObservation> _imports = new(Label, [], null, false);
    JsonElement _exported;

    void Establish()
    {
        _character = Guid.NewGuid();
        _batch = Guid.NewGuid();
        var now = DateTimeOffset.UnixEpoch;
        var section = new SectionObservation("Complete", now);
        _roster = new(Label, [new(_character, Name, 42, now, false, section, section, section)], null, false);
        _inventories = new(Label, [new(_character, Name, section, section, false)], null, false);
        _imports = new(Label, [new(_batch, Label, now, now, 2, false)], null, false);
    }

    void Because()
    {
        var references = Egress.References(_roster.Items.Select(row => row.CharacterId).Concat(_inventories.Items.Select(row => row.CharacterId)));
        _exported = JsonSerializer.SerializeToElement<object[]>(
            [Egress.Characters(_roster, references), Egress.Inventory(_inventories, references), Egress.Imports(_imports)], _json);
    }

    [Fact] public void should_use_the_same_document_alias_in_each_observation() => new[] { Reference(0), Reference(1) }.ShouldEqual(["C1", "C1"]);
    [Fact] public void should_keep_roster_observations() => _exported[0].GetProperty("items")[0].GetProperty("level").GetInt32().ShouldEqual(42);
    [Fact] public void should_keep_import_counts() => _exported[2].GetProperty("items")[0].GetProperty("characterCount").GetInt32().ShouldEqual(2);
    [Fact] public void should_omit_names_identifiers_and_local_labels() =>
        new[] { Name, _character.ToString(), _batch.ToString(), Label }.Any(value => _exported.GetRawText().Contains(value, StringComparison.Ordinal)).ShouldBeFalse();

    [Fact]
    public void should_include_names_only_when_opted_in()
    {
        var references = Egress.References([_character]);
        var withNames = JsonSerializer.Serialize<object[]>(
            [Egress.Characters(_roster, references, includeName: true), Egress.Inventory(_inventories, references, includeName: true)], _json);
        withNames.Contains(Name, StringComparison.Ordinal).ShouldBeTrue();
        withNames.Contains(_character.ToString(), StringComparison.Ordinal).ShouldBeFalse();
    }

    string? Reference(int page) => _exported[page].GetProperty("items")[0].GetProperty("ref").GetString();
}
