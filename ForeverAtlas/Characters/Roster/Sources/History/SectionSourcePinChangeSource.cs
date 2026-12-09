using System.Reactive.Linq;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Characters.Roster.Sources.History;

/// <summary>The section source pins' contribution to Recent changes: the pin changes their own history keeps, and their undo.</summary>
public sealed class SectionSourcePinChangeSource : IRecentChangeSource
{
    /// <inheritdoc/>
    public string Name => "section-source-pin";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.SectionSourcePinned, RecentChangeKind.SectionSourcePinCleared };

    // The event does not name the workspace, so every history is observed and the list keeps its own characters'.
    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<SectionSourcePinHistory>().Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new CharacterChangeUndoPlan<SectionSourcePinHistory>(context, stream => new ReadUndoSectionSourcePinHistory(stream)));

    /// <summary>
    /// The stable key of a pin change. It names the section, because the row words the section and a contributed change
    /// carries no other member for it.
    /// </summary>
    /// <param name="section">The section.</param>
    /// <param name="cleared">Whether the change cleared the pin.</param>
    /// <returns>The key.</returns>
    internal static RecentChangeKey KeyOf(SourcedSection section, bool cleared) =>
        $"section-source-pin-{(cleared ? "cleared" : "set")}-{section.ToString().ToLowerInvariant()}";
}

// Protocol-only protected read of the undo plan, like those in UndoDependencies: the history of a character's stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoSectionSourcePinHistory(Guid CharacterSource)
{
    public UndoSnapshot<SectionSourcePinHistory> Handle([LookUpBy(nameof(CharacterSource))] SectionSourcePinHistory? history) => UndoReadProtection.Snapshot(history);
}
