using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.Keys;
using Cratis.Chronicle.Projections;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.RosterPlan.Setting;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.RosterPlan.Plans;

[ReadModel]
public record RosterPlanMergeEligibility([Key] CharacterId Id, RosterPlan Plan);

public class RosterPlanMergeEligibilityProjection : IProjectionFor<RosterPlanMergeEligibility>
{
    public void Define(IProjectionBuilderFor<RosterPlanMergeEligibility> builder) => builder
        .Passive()
        .NoAutoMap()
        .From<RosterPlanSet>(from => from.Set(model => model.Plan).To(set => set.Plan))
        .From<RosterPlanRestored>(from => from.Set(model => model.Plan).To(restored => restored.Plan))
        .RemovedWith<WorkspaceItemRemoved>()
        .RemovedWith<CharacterRemovedWithWorkspace>();
}

[Command, ProtocolOnly]
internal sealed record CheckRosterPlanMergeEligibility(CharacterId CharacterId)
{
    public bool Handle([LookUpBy(nameof(CharacterId))] RosterPlanMergeEligibility? eligibility)
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }

        return CharacterId is not null && (eligibility is null || eligibility.Plan.IsEmpty);
    }
}
