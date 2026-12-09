using System.Text.Json;
using Cratis.Json;
using ForeverAtlas.Settings.EquipmentWarnings.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Settings.EquipmentWarnings.Preferences;

public class when_saving_equipment_warnings_from_the_existing_payload : Specification
{
    WorkspaceContents _workspace = null!;
    SetEquipmentWarnings _command = null!;
    EquipmentWarningsSet _warning = null!;

    void Establish()
    {
        _workspace = new WorkspaceContents(WorkspaceId.New(), false, [], []);
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new ConceptAsJsonConverterFactory());
        var request = $$"""{"workspaceId":"{{_workspace.Id.Value}}","enchantSlots":[17,4,17]}""";
        _command = JsonSerializer.Deserialize<SetEquipmentWarnings>(request, options)!;
    }

    void Because()
    {
        var result = _command.Handle(_workspace, null);
        result.TryGetResult(out var events).ShouldBeTrue();
        _warning = events!.Single();
    }

    [Fact] public void should_keep_the_default_when_the_threshold_is_omitted() => _warning.RepairThreshold.ShouldEqual(0);

    [Fact] public void should_save_distinct_slots_in_order() => _warning.EnchantSlots.ShouldEqual([4, 17]);
}
