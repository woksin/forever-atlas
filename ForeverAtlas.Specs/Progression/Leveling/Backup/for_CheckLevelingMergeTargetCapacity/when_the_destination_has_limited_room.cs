using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.Backup;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Progression.Leveling.Backup.for_CheckLevelingMergeTargetCapacity;

public class when_the_destination_has_limited_room
{
    [Theory]
    [InlineData(true, LevelingTarget.MaximumTargets, false, false)]
    [InlineData(true, LevelingTarget.MaximumTargets - 1, true, true)]
    [InlineData(false, LevelingTarget.MaximumTargets, true, false)]
    public async Task should_use_only_the_destination_targets(bool inDestination, int additionCount, bool hasCapacity, bool hasPriorTarget)
    {
        await using var scenario = new CommandScenario<CheckLevelingMergeTargetCapacity>();
        var destination = WorkspaceId.New();
        var source = inDestination ? destination : WorkspaceId.New();
        var owner = CharacterId.New();
        scenario.Given.ForEventSource(source).Events(new LevelingTargetSet(source, new(owner, 40, "2031-05-04")));

        var result = await scenario.Execute(new(destination, additionCount));

        result.ShouldBeSuccessful();
        var availability = (LevelingMergeTargetAvailability)result.ResponsePayload!;
        availability.HasCapacity.ShouldEqual(hasCapacity);
        availability.OwnersWithTargets.Contains(owner).ShouldEqual(hasPriorTarget);
        await scenario.ShouldNotHaveAppendedEvents();
    }
}
