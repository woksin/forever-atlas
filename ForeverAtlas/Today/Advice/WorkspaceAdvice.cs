using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Sources.Health;
using ForeverAtlas.Market;
using ForeverAtlas.Notifications.AlertHistory.Listing;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Today.Advice;

internal static class WorkspaceAdvice
{
    internal const int MaxPerSource = 8;
    internal const string TimeAssumption = "Minutes are a fixed planning assumption, not a measurement.";

    internal static async Task<ActivityCandidate[]> Load(WorkspaceContents workspace, string marketKey, AccountSnapshot snapshot,
        CharacterTimer[] timers, IReadModels models, TimeProvider clock, bool allowSharedMarket, SourceOutages outages)
    {
        var workspaceId = workspace.Id;
        var isDemo = snapshot.IsDemo || workspace.IsDemo;
        ActivityCandidate[] sales = allowSharedMarket ? await SalesAdvice.Load(workspaceId, marketKey, snapshot, models, clock, isDemo, outages) : [];
        var upgrades = await GearAdvice.Load(workspaceId, snapshot, models, isDemo);
        var caps = await InstanceAdvice.Load(workspaceId, snapshot, timers, models, isDemo);
        var alerts = isDemo ? [] : (await models.Current<FiredAlert>(alert => alert.WorkspaceId == workspaceId && alert.AcknowledgedAt == null)).ToArray();
        var training = await SecondaryTrainingAdvice.Load(workspaceId, snapshot, models, isDemo);
        var deals = await DealAdvice.Load(workspaceId, marketKey, models, clock);
        var opportunities = isDemo ? [] : await OpportunityAdvice.Load(workspaceId, marketKey, models, clock);
        var mail = await MailCollectionAdvice.Load(workspaceId, snapshot, models, isDemo);
        var disclosableAlerts = allowSharedMarket ? alerts : alerts.Where(alert => alert.CanDiscloseToAdvisor()).ToArray();
        return [.. sales, .. upgrades, .. caps, .. training, .. AlertCandidates(disclosableAlerts), .. deals, .. opportunities, .. mail];
    }

    static IEnumerable<ActivityCandidate> AlertCandidates(IReadOnlyList<FiredAlert> alerts)
    {
        if (alerts.Count == 0) yield break;
        var latest = alerts.Max(alert => alert.FiredAt);
        yield return new("alerts:unacknowledged", ActivityKinds.AlertHistory, "Alert history",
            $"Review {alerts.Count} unacknowledged {(alerts.Count == 1 ? "alert" : "alerts")}", "ALERTS_UNACKNOWLEDGED",
            "These alerts were recorded in this workspace and have not been acknowledged.",
            FormattableString.Invariant($"{alerts.Count}:{latest.UtcTicks}"), 5, AdvisorConfidence.Observed)
        {
            GoldUnknownReason = "Reviewing alerts has no direct gold return.",
            Risk = 0,
            RiskReason = "Review does not take any in-game action.",
            Evidence = [new("Browser alert history", FactTypes.Observed, "Persisted firings, not a claim that the conditions still hold.", latest, false)],
            Assumptions = ["Only recorded, unacknowledged alerts count; missed notifications are not inferred.", TimeAssumption],
            Link = "/alerts"
        };
    }
}
