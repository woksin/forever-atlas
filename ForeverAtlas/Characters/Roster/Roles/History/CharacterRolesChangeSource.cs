using System.Reactive.Linq;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Characters.Roster.Roles.History;

/// <summary>The roles' contribution to Recent changes: the role changes their own history keeps, and their undo.</summary>
public sealed class CharacterRolesChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Set = "character-roles-set";

    /// <inheritdoc/>
    public string Name => "character-roles";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind> { RecentChangeKind.CharacterRolesSet };

    // The roles' events do not name the workspace, so every history is observed and the list keeps its own characters'.
    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<CharacterRolesHistory>().Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new CharacterChangeUndoPlan<CharacterRolesHistory>(context, stream => new ReadUndoCharacterRolesHistory(stream)));
}

// Protocol-only protected read of the undo plan, like those in UndoDependencies: the history of a character's stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoCharacterRolesHistory(Guid CharacterSource)
{
    public UndoSnapshot<CharacterRolesHistory> Handle([LookUpBy(nameof(CharacterSource))] CharacterRolesHistory? history) => UndoReadProtection.Snapshot(history);
}
