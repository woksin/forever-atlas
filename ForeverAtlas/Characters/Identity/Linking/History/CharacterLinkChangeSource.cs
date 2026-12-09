using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Characters.Identity.Linking.History;

/// <summary>
/// The character links' contribution to Recent changes: the links made and removed that their own history keeps on
/// the workspace stream, and the undo of a link. The changes are in the workspace journal's lane, as the legacy rows
/// they replace were.
/// </summary>
public sealed class CharacterLinkChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Linked = "character-linked";
    internal static readonly RecentChangeKey Unlinked = "character-unlinked";

    /// <inheritdoc/>
    public string Name => "character-link";

    /// <inheritdoc/>
    public RecentChangeLane Lane => RecentChangeLane.Workspace;

    // Undoing a link appends an unlinking, which the legacy journal records as the other kind of this same set.
    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.CharacterLinked, RecentChangeKind.CharacterUnlinked };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<CharacterLinkHistory>(history => history.Id == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new CharacterLinkUndoPlan(context));

    internal static RecentChangeKey KeyOf(CharacterLinkChangeKind kind) => kind switch
    {
        CharacterLinkChangeKind.Linked => Linked,
        CharacterLinkChangeKind.Unlinked => Unlinked,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown character link change kind.")
    };

    internal static RecentChangeKind LegacyKindOf(CharacterLinkChangeKind kind) => kind switch
    {
        CharacterLinkChangeKind.Linked => RecentChangeKind.CharacterLinked,
        CharacterLinkChangeKind.Unlinked => RecentChangeKind.CharacterUnlinked,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown character link change kind.")
    };
}
