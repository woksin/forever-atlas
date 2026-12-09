using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Ledger.Gdkp.History;

/// <summary>The GDKP ledger's contribution to Recent changes: the changes to GDKP entries its own history keeps, and their undo.</summary>
public sealed class GdkpCashChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Recorded = "gdkp-cash-recorded";
    internal static readonly RecentChangeKey Revised = "gdkp-cash-revised";
    internal static readonly RecentChangeKey Voided = "gdkp-cash-voided";
    internal static readonly RecentChangeKey Unvoided = "gdkp-cash-unvoided";

    /// <inheritdoc/>
    public string Name => "ledger-gdkp";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind>
    {
        RecentChangeKind.GdkpCashRecorded, RecentChangeKind.GdkpCashRevised, RecentChangeKind.GdkpCashVoided, RecentChangeKind.GdkpCashUnvoided
    };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<GdkpCashHistory>(history => history.WorkspaceId == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new GdkpCashUndoPlan(context));

    internal static RecentChangeKey KeyOf(RecentChangeKind kind) => kind switch
    {
        RecentChangeKind.GdkpCashRecorded => Recorded,
        RecentChangeKind.GdkpCashRevised => Revised,
        RecentChangeKind.GdkpCashVoided => Voided,
        _ => Unvoided
    };
}
