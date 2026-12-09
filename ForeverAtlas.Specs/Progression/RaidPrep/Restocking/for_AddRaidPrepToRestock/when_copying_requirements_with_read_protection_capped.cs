using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.RaidPrep;
using ForeverAtlas.Progression.RaidPrep.Assigning;
using ForeverAtlas.Progression.RaidPrep.Restocking;
using ForeverAtlas.Progression.RaidPrep.Templates;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Progression.RaidPrep.Restocking.for_AddRaidPrepToRestock;

public class when_copying_requirements_with_read_protection_capped : Specification
{
    public enum AssignmentState
    {
        Missing,
        Itemless,
        WithItems
    }

    [Theory]
    [InlineData("Off", AssignmentState.Missing)]
    [InlineData("Measure", AssignmentState.Missing)]
    [InlineData("Off", AssignmentState.Itemless)]
    [InlineData("Measure", AssignmentState.Itemless)]
    [InlineData("Off", AssignmentState.WithItems)]
    [InlineData("Measure", AssignmentState.WithItems)]
    public async Task should_preserve_the_first_refusal(string maximumMode, AssignmentState assignmentState)
    {
        await using var scenario = new CommandScenario<AddRaidPrepToRestock>();
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode }).Build());
        var workspace = WorkspaceId.New();
        var character = CharacterId.New();
        var template = new RaidPrepTemplateId(Guid.NewGuid());
        var assignment = new RaidPrepAssignmentId(Guid.NewGuid());
        var hasItems = assignmentState == AssignmentState.WithItems;
        scenario.Given.ForEventSource(workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new RaidPrepTemplateSaved(new(template, "Prep", hasItems ? [new(1, "Potion", 2, null, null)] : [], ["Check gear"])));
        if (assignmentState != AssignmentState.Missing)
        {
            scenario.Given.ForEventSource(workspace).Events(new RaidPrepAssigned(new(
                assignment, template, "Prep", character, null, null, hasItems ? [new(1, "Potion", 2)] : [], ["Check gear"], [])));
        }
        scenario.Given.ForEventSource(character).Events(new CharacterObserved(
            workspace, ImportBatchId.For(workspace, "initial"), "account", "alt", "Alt", null, null, 60, null, "eu", "forever", DateTimeOffset.UnixEpoch, false));

        var result = await scenario.Execute(new(workspace, assignment), TestContext.Current.CancellationToken);

        result.ShouldBeAuthorized();
        if (hasItems)
        {
            result.ShouldBeValid();
            result.ShouldHaveExceptions();
            result.IsMissingHandler.ShouldBeFalse();
            result.IsRetryable.ShouldBeFalse();
        }
        else
        {
            result.ShouldNotHaveExceptions();
            result.ValidationResults.ShouldContain(error =>
                error.Reason == ValidationResultReason.Rule && error.Members.SequenceEqual(["assignmentId"]));
        }
        await scenario.ShouldNotHaveAppendedEvents();
    }
}
