using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Accounts.Import.Upload;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_PreviewSavedVariables;

public class when_previewing_an_already_imported_batch : Specification
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CommandScenario<PreviewSavedVariables> _scenario = new();
    CommandResult _result = null!;

    void Establish()
    {
        BatchKey batchKey = "addon:fixture-device-01:7";
        var batchId = ImportBatchId.For(_workspace, batchKey);
        var timestamp = new DateTimeOffset(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
        _scenario.Given.ForEventSource(batchId).ReadModel(
            new ImportBatch(batchId, _workspace, batchKey, "forever-atlas-addon", "0.1.0", 7, timestamp, timestamp, 2, false));
    }

    async Task Because()
    {
        var content = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "savedvariables", "ForeverAtlas.v1.lua"));
        _result = await _scenario.Execute(new(_workspace, content));
    }

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_return_a_successful_preview() => _result.ShouldBeSuccessful();

    [Fact]
    public void should_flag_the_batch_as_already_imported() => ((ImportPreview)_result.ResponsePayload!).AlreadyImported.ShouldBeTrue();

    [Fact]
    public void should_show_the_two_characters() => ((ImportPreview)_result.ResponsePayload!).Characters.Count().ShouldEqual(2);

    [Fact]
    public Task should_not_append_events() => _scenario.ShouldNotHaveAppendedEvents();
}
