using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Content.Fixture.Loading.Demo.given;

/// <summary>A demo context whose presence checks report either no fixture facts or every one of them as loaded.</summary>
public class a_content_fixture_seed : a_demo_seed_context
{
    protected DemoSeedContext ContextWith(bool alreadyLoaded)
    {
        var commands = Substitute.For<ICommandPipeline>();
        commands.Execute<bool?>(Arg.Any<object>(), Arg.Any<ValidationResultSeverity?>())
            .Returns(_ => Task.FromResult(new CommandResult<bool?>(alreadyLoaded)));
        return DemoSeedContext.For(workspace, anchor, export, commands);
    }
}
