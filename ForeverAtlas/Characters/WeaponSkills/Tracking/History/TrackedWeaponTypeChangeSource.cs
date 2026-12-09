using System.Reactive.Linq;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Characters.WeaponSkills.Tracking.History;

/// <summary>The tracked weapon type's contribution to Recent changes: the changes its own history keeps, and their undo.</summary>
public sealed class TrackedWeaponTypeChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Changed = "tracked-weapon-type-changed";

    /// <inheritdoc/>
    public string Name => "tracked-weapon-type";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind> { RecentChangeKind.TrackedWeaponTypeChanged };

    // The event does not name the workspace, so every history is observed and the list keeps its own characters'.
    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<TrackedWeaponTypeHistory>().Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new CharacterChangeUndoPlan<TrackedWeaponTypeHistory>(context, stream => new ReadUndoTrackedWeaponTypeHistory(stream)));
}

// Protocol-only protected read of the undo plan, like those in UndoDependencies: the history of a character's stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoTrackedWeaponTypeHistory(Guid CharacterSource)
{
    public UndoSnapshot<TrackedWeaponTypeHistory> Handle([LookUpBy(nameof(CharacterSource))] TrackedWeaponTypeHistory? history) => UndoReadProtection.Snapshot(history);
}
