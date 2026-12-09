using System.Globalization;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Keys;
using Cratis.Chronicle.Projections;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Talents.DeletingBuild;
using ForeverAtlas.Characters.Talents.RenamingBuild;
using ForeverAtlas.Characters.Talents.SavingBuild;
using ForeverAtlas.Characters.Talents.SettingTarget;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Talents.Plans;

[ReadModel]
public record TalentPlanMergeEligibility([Key] CharacterId Id)
{
    public IDictionary<string, TalentBuildId> SavedIds { get; init; } = new Dictionary<string, TalentBuildId>();

    public IDictionary<string, TalentBuildId> DeletedIds { get; init; } = new Dictionary<string, TalentBuildId>();

    public IDictionary<string, TalentBuildId?> RestoreAddresses { get; init; } = new Dictionary<string, TalentBuildId?>();

    public IDictionary<string, TalentBuildId?> RestoreInsertions { get; init; } = new Dictionary<string, TalentBuildId?>();

    internal bool HasBuilds()
    {
        var ids = new HashSet<TalentBuildId>();
        var positions = SavedIds.Keys.Concat(DeletedIds.Keys).Concat(RestoreAddresses.Keys)
            .OrderBy(position => ulong.Parse(position, CultureInfo.InvariantCulture));

        foreach (var position in positions)
        {
            if (SavedIds.TryGetValue(position, out var saved))
            {
                ids.Add(saved);
            }
            else if (DeletedIds.TryGetValue(position, out var deleted))
            {
                ids.Remove(deleted);
            }
            else if (RestoreAddresses[position] is { } address)
            {
                // A restore removes every build at the address; the inserted build can have a different ID.
                ids.Remove(address);
                if (RestoreInsertions.TryGetValue(position, out var insertion) && insertion is not null)
                {
                    ids.Add(insertion);
                }
            }
        }

        return ids.Count != 0;
    }
}

public class TalentPlanMergeEligibilityProjection : IProjectionFor<TalentPlanMergeEligibility>
{
    public void Define(IProjectionBuilderFor<TalentPlanMergeEligibility> builder) => builder
        .Passive()
        .NoAutoMap()
        .From<TalentBuildSaved>(from => from
            .Set(model => model.SavedIds, (EventContext context) => context.SequenceNumber.Value).To(saved => saved.Build.Id))
        .From<TalentBuildDeleted>(from => from
            .Set(model => model.DeletedIds, (EventContext context) => context.SequenceNumber.Value).To(deleted => deleted.BuildId))
        .From<TalentPlanChangeRestored>(from => from
            .Set(model => model.RestoreAddresses, (EventContext context) => context.SequenceNumber.Value).To(restored => restored.BuildId)
            .Set(model => model.RestoreInsertions, (EventContext context) => context.SequenceNumber.Value)
            .To($"{nameof(TalentPlanChangeRestored.Build)}.{nameof(TalentBuild.Id)}"))
        // Names and targets do not affect occupancy, but changes to them must still conflict with a merge.
        .From<TalentBuildRenamed>()
        .From<TalentBuildTargetSet>()
        .RemovedWith<WorkspaceItemRemoved>()
        .RemovedWith<CharacterRemovedWithWorkspace>();
}

[Command, ProtocolOnly]
internal sealed record CheckTalentPlanMergeEligibility(CharacterId CharacterId)
{
    public bool Handle([LookUpBy(nameof(CharacterId))] TalentPlanMergeEligibility? eligibility)
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }

        return CharacterId is not null && eligibility?.HasBuilds() != true;
    }
}
