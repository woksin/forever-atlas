using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Sources.ScanImporting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Market.Sources.ScanImporting.for_ImportAuctionatorScan;

public class when_the_selected_workspace_differs_from_the_pairing : Specification
{
    readonly CommandScenario<ImportAuctionatorScan> _scenario = new();
    readonly WorkspaceId _paired = WorkspaceId.New();
    readonly WorkspaceId _selected = WorkspaceId.New();
    CommandResult _result = null!;

    void Establish()
    {
        _scenario.Services.AddSingleton(new MarketProviderRegistry([]));
        _scenario.Services.AddSingleton(TimeProvider.System);
        _scenario.Given.ForEventSource(_paired).Events(new WorkspaceCreated(new("Paired"), false));
        _scenario.Given.ForEventSource(_selected).Events(new WorkspaceCreated(new("Selected"), false));
    }

    async Task Because() => _result = await _scenario.Execute(new("fixture", DateTimeOffset.UnixEpoch.AddDays(1),
        [new("realm key", "EU", "PvE", "Alliance")], ConnectorWorkspaceId: _paired, WorkspaceId: _selected));

    [Fact]
    public void should_refuse_the_pairing() => _result.ValidationResults.ShouldContain(result =>
        result.Members.Contains(nameof(ImportAuctionatorScan.ConnectorWorkspaceId), StringComparer.OrdinalIgnoreCase));

    [Fact]
    public Task should_not_append_import_events() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();
}
