using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.Keys;
using Cratis.Chronicle.Projections;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Market.Watchlist.OrganizingItem;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Watchlist.Listing;

[ReadModel]
public record WatchlistEntryMergeEligibility([Key] WatchlistEntryId Id)
{
    public bool Added { get; init; }

    public WatchlistOrganization? Organization { get; init; }

    internal bool Exists => Added || Organization is not null;
}

public class WatchlistEntryMergeEligibilityProjection : IProjectionFor<WatchlistEntryMergeEligibility>
{
    public void Define(IProjectionBuilderFor<WatchlistEntryMergeEligibility> builder) => builder
        .Passive()
        .NoAutoMap()
        .From<ItemAddedToWatchlist>(from => from.Set(model => model.Added).ToValue(true))
        // Organization takes over the existence decision: non-null creates an entry and null removes it.
        .From<WatchlistItemOrganized>(from => from
            .Set(model => model.Added).ToValue(false)
            .Set(model => model.Organization).To(organized => organized.Organization))
        // The alert band does not affect existence, but changes to it must still conflict with a merge.
        .From<WatchlistAlertThresholdSet>()
        .RemovedWith<ItemRemovedFromWatchlist>()
        .RemovedWith<WorkspaceItemRemoved>()
        .RemovedWith<WatchlistEntryRemovedWithWorkspace>();
}

internal sealed record WatchlistEntryMergeStatus(bool Exists, WatchlistOrganization? Organization);

[Command, ProtocolOnly]
internal sealed record CheckWatchlistEntryMergeEligibility(WatchlistEntryId EntryId)
{
    public WatchlistEntryMergeStatus Handle([LookUpBy(nameof(EntryId))] WatchlistEntryMergeEligibility? eligibility)
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }

        return new(eligibility?.Exists == true, eligibility?.Organization);
    }
}
