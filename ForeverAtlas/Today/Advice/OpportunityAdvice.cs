using System.Globalization;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities.Alerts;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Advice;

internal static class OpportunityAdvice
{
    const int MaxReviews = 3;

    internal static async Task<ActivityCandidate[]> Load(WorkspaceId workspace, string marketKey, IReadModels models, TimeProvider clock)
    {
        if (string.IsNullOrWhiteSpace(marketKey)) return [];
        var alerts = await OpportunityAlert.Read(workspace, marketKey, models, clock);
        return alerts.OrderByDescending(alert => alert.ObservedAt).ThenBy(alert => alert.ItemId).Take(MaxReviews)
            .Select(alert => new ActivityCandidate($"opportunity:{alert.SubjectKey}", ActivityKinds.MarketOpportunity, "Market",
                AdviceNotes.OpportunityTitle(), "OPPORTUNITY_WATCH_MATCH",
                AdviceNotes.AsWritten("A recent observed ask matched your watch threshold. Verify the listing in game before acting."),
                alert.Key, 5, AdvisorConfidence.Observed)
            {
                ItemId = alert.ItemId,
                GoldUnknownReason = AdviceNotes.AsWritten("A watched ask does not establish executable cost, expected return or downside."),
                RiskReason = AdviceNotes.AsWritten("Review only; no gold or materials are committed."),
                // Review stays out of the automatic session plan until there is actionable evidence.
                Prerequisites = [new("Executable depth and economics", PrerequisiteStates.Unknown,
                    "A fresh ask alone cannot establish executable depth or economics.")],
                Deadline = alert.ValidUntil,
                Evidence = [new(alert.Source.Value, FactTypes.Observed,
                    string.Create(CultureInfo.InvariantCulture, $"{alert.AskCopper}c"), alert.ObservedAt, false)],
                Link = $"/market?tab=opportunities&workspace={workspace.Value:D}"
            }).ToArray();
    }
}
