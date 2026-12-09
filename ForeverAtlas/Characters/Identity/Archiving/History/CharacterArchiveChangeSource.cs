using System.Reactive.Linq;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Characters.Identity.Archiving.History;

/// <summary>Archiving's contribution to Recent changes: the archivings and restorings its own history keeps, and the undo of an archiving.</summary>
public sealed class CharacterArchiveChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Archived = "character-archived";
    internal static readonly RecentChangeKey Restored = "character-restored";

    /// <inheritdoc/>
    public string Name => "character-archive";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.CharacterArchived, RecentChangeKind.CharacterRestored };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<CharacterArchiveHistory>().Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new CharacterChangeUndoPlan<CharacterArchiveHistory>(context, stream => new ReadUndoCharacterArchiveHistory(stream)));
}

// Protocol-only protected read of the undo plan, like those in UndoDependencies: the history of a character's stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoCharacterArchiveHistory(Guid CharacterSource)
{
    public UndoSnapshot<CharacterArchiveHistory> Handle([LookUpBy(nameof(CharacterSource))] CharacterArchiveHistory? history) => UndoReadProtection.Snapshot(history);
}
