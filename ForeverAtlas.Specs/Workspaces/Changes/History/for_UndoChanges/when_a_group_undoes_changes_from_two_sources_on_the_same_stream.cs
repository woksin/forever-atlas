using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Inventory.Reservations.Reserve;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Specs.Workspaces.Changes.History.for_UndoChanges.given;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_UndoChanges;

public class when_a_group_undoes_changes_from_two_sources_on_the_same_stream : a_source_with_one_contributed_change
{
    CommandResult _result = null!;

    async Task Because() => _result = await scenario.Execute(command);

    [Fact]
    public void should_accept_the_group_as_one_result() => _result.ShouldBeSuccessful();

    [Fact]
    public Task should_append_every_compensation_and_marker_once_newest_first() => scenario.ShouldHaveAppendedEventsInOrder(
        new LevelingTargetSet(workspace, other),
        new StreamChangeUndone(SourceChange),
        new ItemReserveSet(workspace, ReservedItem, 0, string.Empty),
        new StreamChangeUndone(ReserveChange));

    [Fact]
    public void should_plan_the_source_once_for_the_whole_command() => source.Plans.ShouldEqual(1);

    [Fact]
    public void should_tell_the_plan_about_the_member_it_undid() => source.Applications.ShouldEqual(1);
}
