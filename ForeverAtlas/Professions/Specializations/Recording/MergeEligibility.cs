using System.Globalization;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Keys;
using Cratis.Chronicle.Projections;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Professions.Specializations.Recording;

[ReadModel]
public record ProfessionSpecializationMergeEligibility([Key] CharacterId Id)
{
    public IDictionary<string, string> RecordedKeys { get; init; } = new Dictionary<string, string>();

    public IDictionary<string, string> ClearedKeys { get; init; } = new Dictionary<string, string>();

    internal bool HasEntries()
    {
        var lastClearByProfession = ClearedKeys.GroupBy(clear => clear.Value, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Max(clear => Position(clear.Key)), StringComparer.Ordinal);

        return RecordedKeys.Any(recorded => !lastClearByProfession.TryGetValue(recorded.Value, out var lastClear) || Position(recorded.Key) > lastClear);
    }

    static ulong Position(string key) => ulong.Parse(key, CultureInfo.InvariantCulture);
}

public class ProfessionSpecializationMergeEligibilityProjection : IProjectionFor<ProfessionSpecializationMergeEligibility>
{
    public void Define(IProjectionBuilderFor<ProfessionSpecializationMergeEligibility> builder) => builder
        .Passive()
        .NoAutoMap()
        // Historic profession keys can contain punctuation Chronicle disallows in dictionary keys; keep them as values.
        .From<ProfessionSpecializationRecorded>(from => from
            .Set(model => model.RecordedKeys, (EventContext context) => context.SequenceNumber.Value).To(recorded => recorded.Entry.ProfessionKey))
        .From<ProfessionSpecializationCleared>(from => from
            .Set(model => model.ClearedKeys, (EventContext context) => context.SequenceNumber.Value).To(cleared => cleared.ProfessionKey))
        .RemovedWith<WorkspaceItemRemoved>()
        .RemovedWith<CharacterRemovedWithWorkspace>();
}

[Command, ProtocolOnly]
internal sealed record CheckProfessionSpecializationMergeEligibility(CharacterId CharacterId)
{
    public bool Handle([LookUpBy(nameof(CharacterId))] ProfessionSpecializationMergeEligibility? eligibility)
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }

        return CharacterId is not null && eligibility?.HasEntries() != true;
    }
}
