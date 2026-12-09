using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Market.Selling.History;

/// <summary>
/// The sell settings' contribution to Recent changes: the keep rule, auction fee assumption and posting rule changes
/// their own history keeps, and their undo.
/// </summary>
public sealed class SellSettingsChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey KeepAdded = "sell-keep-added";
    internal static readonly RecentChangeKey KeepRemoved = "sell-keep-removed";
    internal static readonly RecentChangeKey AssumptionsChanged = "auction-fee-assumptions-changed";
    internal static readonly RecentChangeKey PostingRuleChanged = "auction-posting-rule-changed";

    /// <inheritdoc/>
    public string Name => "market-sell-settings";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind>
    {
        RecentChangeKind.SellKeepAdded, RecentChangeKind.SellKeepRemoved,
        RecentChangeKind.AuctionFeeAssumptionsChanged, RecentChangeKind.AuctionPostingRuleChanged
    };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models)
    {
        // The events on the stream do not name the workspace; the stream's identity does.
        var stream = SellPreferencesId.For(workspace);
        return models.Observe<SellSettingsHistory>(history => history.Id == stream)
            .Select(histories => histories.SelectMany(history => history.ToChanges(workspace)));
    }

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new SellSettingsUndoPlan(context));

    internal static RecentChangeKey KeyOf(RecentChangeKind kind) => kind switch
    {
        RecentChangeKind.SellKeepAdded => KeepAdded,
        RecentChangeKind.SellKeepRemoved => KeepRemoved,
        RecentChangeKind.AuctionFeeAssumptionsChanged => AssumptionsChanged,
        _ => PostingRuleChanged
    };
}
