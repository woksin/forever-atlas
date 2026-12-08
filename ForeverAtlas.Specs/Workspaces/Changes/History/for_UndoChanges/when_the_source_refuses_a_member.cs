using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Specs.Workspaces.Changes.History.for_UndoChanges.given;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_UndoChanges;

public class when_the_source_refuses_a_member : a_source_with_one_contributed_change
{
    CommandResult _result = null!;

    protected override bool Refuses => true;

    async Task Because() => _result = await scenario.Execute(command);

    [Fact]
    public void should_refuse_the_whole_group_with_the_reason_code() => _result.ShouldHaveValidationErrors();

    [Fact]
    public void should_carry_the_code_of_the_refusal() =>
        _result.ValidationResults.ShouldContain(validation => validation.ReasonDetail == "specs.refused");

    [Fact]
    public Task should_append_nothing() => scenario.ShouldNotHaveAppendedEvents();
}
