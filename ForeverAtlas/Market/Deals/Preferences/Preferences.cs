using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Deals.Excluding;
using ForeverAtlas.Market.Deals.Setting;
using ForeverAtlas.Market.Prices;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Deals.Preferences;

public record DealPreferencesId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static DealPreferencesId For(WorkspaceId workspaceId) => new(ObservationIdentifier.For("deal-preferences", workspaceId));

    internal static Result<DealPreferencesId, ValidationResult> Active(WorkspaceId workspaceId, WorkspaceContents? workspace) =>
        workspace is { IsDeleted: false }
            ? For(workspaceId)
            : ValidationResult.Error("Choose an active workspace.", ["WorkspaceId"]);
}

/// <summary>
/// What a workspace accepts as a deal.
/// </summary>
/// <param name="BelowTypicalPercent">An ask counts as below typical when it is under this share of the typical price.</param>
/// <param name="MaxScanAgeHours">A scan older than this is stale.</param>
/// <param name="ShowStale">Whether deals from stale scans are listed, marked stale, instead of left out.</param>
/// <param name="MinimumHistorySamples">Fewest earlier priced observations a typical price is computed from.</param>
/// <param name="MinimumConfidence">Lowest evidence class of a typical price, one of <see cref="ConfidenceClasses"/>.</param>
/// <param name="MinimumProfitCopper">Smallest comparison gap in copper per unit or per craft a deal must show.</param>
/// <param name="Kinds">The deal kinds to include, from <see cref="DealKinds.Computed"/>.</param>
public record DealThresholds(
    int BelowTypicalPercent, int MaxScanAgeHours, bool ShowStale, int MinimumHistorySamples, string MinimumConfidence,
    long MinimumProfitCopper, string[] Kinds)
{
    public static readonly DealThresholds Default = new(60, 24, false, 6, ConfidenceClasses.Medium, 0, DealKinds.Computed);
}

[ReadModel]
public record DealPreferences(DealPreferencesId Id, DealThresholds Thresholds, int[] ExcludedItemIds)
{
    internal const int MaximumExcludedItems = 500;

    public static ISubject<IEnumerable<DealPreferences>> DealPreferencesForWorkspace(WorkspaceId workspaceId, IReadModels models)
    {
        var id = DealPreferencesId.For(workspaceId);
        return models.Observe<DealPreferences>(preferences => preferences.Id == id);
    }

    public static DealPreferences Reduce(DealThresholdsSet changed, DealPreferences? current, EventContext context) =>
        (current ?? Empty(new(Guid.Parse(context.EventSourceId.Value)))) with { Thresholds = changed.Thresholds };

    public static DealPreferences Reduce(DealItemExclusionChanged changed, DealPreferences? current, EventContext context)
    {
        var preferences = current ?? Empty(new(Guid.Parse(context.EventSourceId.Value)));
        var ids = preferences.ExcludedItemIds.Where(id => id != changed.ItemId);
        return preferences with { ExcludedItemIds = [.. (changed.Excluded ? ids.Append(changed.ItemId).Order() : ids)] };
    }

    public static DealPreferences? Reduce(WorkspaceItemRemoved removed, DealPreferences? current) => null;
    public static DealPreferences? Reduce(DealPreferencesRemovedWithWorkspace removed, DealPreferences? current) => null;

    internal static DealPreferences Empty(DealPreferencesId id) => new(id, DealThresholds.Default, []);

    internal static async Task<DealPreferences> Load(WorkspaceId workspaceId, IReadModels models)
    {
        var id = DealPreferencesId.For(workspaceId);
        return await models.GetInstanceById<DealPreferences>(id.Value) ?? Empty(id);
    }
}

/// <summary>
/// The deal preferences of a workspace as set, for the workspace export. Deals are not exported: they are derived
/// again from the retained scans.
/// </summary>
public record DealPreferencesExport(DealThresholds Thresholds, int[] ExcludedItemIds);
