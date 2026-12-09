using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Market.Deals.History;

/// <summary>
/// The buy rules' contribution to Recent changes: the rule changes their own history keeps, and their undo.
/// </summary>
public sealed class BuyRuleChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Changed = "auction-buy-rule-changed";

    /// <inheritdoc/>
    public string Name => "market-buy-rules";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind> { RecentChangeKind.AuctionBuyRuleChanged };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models)
    {
        // The events on the stream do not name the workspace; the stream's identity does.
        var stream = DealPreferencesId.For(workspace);
        return models.Observe<BuyRuleHistory>(history => history.Id == stream)
            .Select(histories => histories.SelectMany(history => history.ToChanges(workspace)));
    }

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new BuyRuleUndoPlan(context));
}
