using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Groups.NightPicker.Proposing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Groups.NightPicker.for_ProposeRaidNights;

public class when_submitting_invalid_dates : Specification
{
    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(8, false)]
    public async Task should_refuse_anything_other_than_two_to_seven_distinct_dates(int count, bool duplicate)
    {
        await using var scenario = new CommandScenario<ProposeRaidNights>();
        var workspace = WorkspaceId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false));
        var first = new DateOnly(2027, 1, 8);
        var dates = Enumerable.Range(0, count).Select(index => first.AddDays(duplicate ? 0 : index)).ToArray();

        var result = await scenario.Execute(new(workspace, new(Guid.NewGuid()), dates), TestContext.Current.CancellationToken);

        result.ValidationResults.ShouldContain(validation => validation.Reason == ValidationResultReason.Rule &&
            validation.Members.Contains(nameof(ProposeRaidNights.Dates), StringComparer.OrdinalIgnoreCase));
        await scenario.ShouldNotHaveAppendedEvents();
    }
}
