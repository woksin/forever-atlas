using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Reputation.ObservationHistory;

/// <summary>Bounded, dated reputation evidence; rates and ETA are derived on read.</summary>
[ReadModel]
public record ReputationObservationHistory(CharacterId Id, ReputationSnapshot[] Snapshots)
{
    internal const int MaximumSnapshots = 64;
    const int MaximumFactionRows = 200;

    public static ReputationObservationHistory? Reduce(WorkspaceItemRemoved removed, ReputationObservationHistory? current) => null;
    public static ReputationObservationHistory? Reduce(CharacterRemovedWithWorkspace removed, ReputationObservationHistory? current) => null;

    public static ReputationObservationHistory? Reduce(ReputationObserved observed, ReputationObservationHistory? current, EventContext context)
    {
        if (observed.ObservedAt is not { } at) return current;

        current ??= new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), []);
        var factions = BoundedFactions(observed);
        var existing = current.Snapshots.FirstOrDefault(snapshot => snapshot.At == at);
        if (existing is not null)
        {
            if (existing.Factions.SequenceEqual(factions)) return current;
            // Contradictory exports at the same observation time are not two independent endpoints.
            factions = [];
        }

        return current with
        {
            Snapshots = [.. current.Snapshots.Where(snapshot => snapshot.At != at).Append(new(at, factions))
                .OrderBy(snapshot => snapshot.At).TakeLast(MaximumSnapshots)]
        };
    }

    static ObservedFaction[] BoundedFactions(ReputationObserved observed)
    {
        if (observed.Completeness == SectionCompleteness.Unknown) return [];
        var rows = observed.Factions.Take(MaximumFactionRows + 1).ToArray();
        return rows.Length > MaximumFactionRows ? [] : [.. rows.OfType<ObservedFaction>()
            .Distinct().OrderBy(row => row.FactionId).ThenBy(row => row.Standing).ThenBy(row => row.Value).ThenBy(row => row.Max)];
    }
}

public record ReputationSnapshot(DateTimeOffset At, ObservedFaction[] Factions);
