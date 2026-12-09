using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Talents;
using ForeverAtlas.Characters.Talents.DeletingBuild;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Characters.Talents.SavingBuild;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Characters.Talents.Plans.for_CheckTalentPlanMergeEligibility;

public class when_a_restore_inserts_a_build_under_a_different_id : Specification
{
    readonly CommandScenario<CheckTalentPlanMergeEligibility> _scenario = new();
    readonly CharacterId _character = CharacterId.New();

    void Establish()
    {
        var workspace = WorkspaceId.New();
        var original = new TalentBuild(new(Guid.NewGuid()), new("Original"), []);
        var replacement = new TalentBuild(new(Guid.NewGuid()), new("Replacement"), []);
        _scenario.Given.ForEventSource(_character).Events(
            new TalentBuildSaved(workspace, original),
            new TalentPlanChangeRestored(workspace, original.Id, replacement, null),
            new TalentBuildDeleted(workspace, original.Id));
    }

    Task Because() => _scenario.Execute(new(_character));

    [Fact]
    public void should_refuse_merge_because_the_replacement_survived() =>
        ((bool)_scenario.LastResult!.ResponsePayload!).ShouldBeFalse();

    async Task Destroy() => await _scenario.DisposeAsync();
}
