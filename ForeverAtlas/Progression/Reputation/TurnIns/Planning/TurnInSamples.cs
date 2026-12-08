using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Reputation.ObservationHistory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.Reputation.TurnIns.Planning;

[ReadModel]
public record TurnInSample(TurnInSampleId Id, TurnInObservation Observation, int Gain)
{
    [NotAnExport("Reads private observation times for one faction in the active workspace.")]
    public static ISubject<IEnumerable<TurnInSample>> TurnInSamplesForFaction(
        WorkspaceId workspaceId, CharacterId characterId, FactionKey factionId, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
            models.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDemo && !row.IsDeleted),
            models.Observe<CharacterDetail>(row => row.Id == characterId && row.WorkspaceId == workspaceId && !row.IsDemo && row.RetiredAt == null),
            models.Observe<ReputationObservationHistory>(row => row.Id == characterId),
            (workspaces, characters, histories) => workspaces.Any(row => WorkspaceContents.OwnsCharacter(row, characterId)) && characters.Any()
                ? TurnInSamples.For(histories.FirstOrDefault(), factionId?.Value ?? 0, clock.GetUtcNow()) : []).AsLiveQuery();
}

internal static class TurnInSamples
{
    internal static IEnumerable<TurnInSample> For(ReputationObservationHistory? history, int factionId, DateTimeOffset now)
    {
        var snapshots = (history?.Snapshots ?? []).Where(snapshot => snapshot.At <= now).ToArray();
        var spans = StandingEvidence.ObservedSpans(snapshots, factionId);
        // Keep adjacency even for an unknown or contradictory snapshot: do not silently bridge it.
        for (var index = snapshots.Length - 1; index > 0; index--)
        {
            var before = snapshots[index - 1];
            var after = snapshots[index];
            var observation = new TurnInObservation(before.At, after.At);
            if (observation.IsValid() && StandingEvidence.NumericStanding(before, factionId) is { } start &&
                StandingEvidence.NumericStanding(after, factionId) is { } end &&
                StandingEvidence.Gain(start, end, spans) is > 0 and <= TurnInRecipe.MaximumAmount and var gain)
                yield return new(new TurnInSampleId(string.Create(CultureInfo.InvariantCulture, $"{before.At.UtcTicks}:{after.At.UtcTicks}")),
                    observation, (int)gain);
        }
    }
}
