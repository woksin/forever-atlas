using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Accounts.Import.Demo.given;

/// <summary>A demo workspace A and a second real workspace B, both seeded from the same fixed anchor.</summary>
public class a_demo_seed_context : Specification
{
    protected static readonly DateTimeOffset anchor = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    protected readonly WorkspaceId workspace = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));
    protected readonly WorkspaceId otherWorkspace = new(Guid.Parse("22222222-2222-2222-2222-222222222222"));
    protected AccountExport export = null!;
    protected DemoSeedContext context = null!;
    protected DemoSeedContext otherContext = null!;

    void Establish()
    {
        export = DemoAccountFixture.Build(anchor, includeWorkspaceSamples: true);
        var commands = Substitute.For<ICommandPipeline>();
        commands.Execute<bool?>(Arg.Any<object>(), Arg.Any<ValidationResultSeverity?>())
            .Returns(_ => Task.FromResult(new CommandResult<bool?>(false)));
        context = DemoSeedContext.For(workspace, anchor, export, commands);
        otherContext = DemoSeedContext.For(otherWorkspace, anchor, export, commands);
    }
}
