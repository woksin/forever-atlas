using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Workspaces;


namespace ForeverAtlas.Specs.Accounts.Import.Importing.when_importing_the_same_batch_again;

public class when_importing_the_same_batch_again : Specification
{
    readonly DateTimeOffset _now = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CommandScenario<ImportAccountExport> _scenario = new();
    AccountExport _export = null!;
    CommandResult _result = null!;

    void Establish()
    {
        _export = DemoAccountFixture.Build(_now);
        _scenario.Given.ForEventSource(ImportBatchId.For(_workspace, _export.BatchId)).Events(new AccountExportImported(
            _workspace, _export.BatchId, _export.AccountAlias, _export.Source.Id, _export.Source.Version,
            _export.Source.ExportGeneration, _export.Game.Build, _export.ExportedAt, 3, false));
    }

    async Task Because() => _result = await _scenario.Execute(new(_workspace, _export));

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_accept_the_repeated_import() => _result.ShouldBeSuccessful();

    [Fact]
    public Task should_append_nothing() => _scenario.ShouldNotHaveAppendedEvents();
}
