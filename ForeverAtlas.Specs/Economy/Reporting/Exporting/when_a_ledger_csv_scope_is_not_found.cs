using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Reporting.Exporting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Specs.Economy.Reporting.Exporting;

public class when_a_ledger_csv_scope_is_not_found : Specification
{
    [Theory]
    [InlineData("foreign-character")]
    [InlineData("deleted-workspace")]
    [InlineData("missing-workspace")]
    public async Task should_return_not_found(string scenario)
    {
        var selected = WorkspaceId.New();
        var character = CharacterId.New();
        var other = WorkspaceId.New();
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<WorkspaceContents>(other.Value).Returns(Task.FromResult<WorkspaceContents?>(new(other, false, [character.Value], [])));
        WorkspaceContents? contents = scenario == "missing-workspace" ? null : new(selected, scenario == "deleted-workspace", [], []);
        models.GetInstanceById<WorkspaceContents>(selected.Value).Returns(Task.FromResult(contents));
        var controller = new AccountingCsvController(models, TimeProvider.System);

        var result = await controller.Ledger(selected.Value, scenario == "foreign-character" ? character.Value : null, CancellationToken.None);

        result.ShouldBeOfExactType<NotFoundResult>();
    }
}
