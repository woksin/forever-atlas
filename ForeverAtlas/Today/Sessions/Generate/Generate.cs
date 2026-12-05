using System.Security.Cryptography;
using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Today.Advice.Current;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Today.Sessions.Generate;

public record PlanId(Guid Value) : EventSourceId<Guid>(Value);

public record RecommendationId(Guid Value) : EventSourceId<Guid>(Value);

// Retain the decision, not source text, reminder labels, provider payloads or a copy of the price book.
public record SavedStep(Guid RecommendationId, string ActivityKey, int StartMinute, int Minutes);

[EventType("session-plan-generated")]
public record SessionPlanGenerated(WorkspaceId WorkspaceId, string MarketKey, string Objective, int AvailableMinutes,
    long ReserveCopper, string ModelVersion, DateTimeOffset EvaluatedAt, DateTimeOffset ValidUntil, Guid? SupersedesPlanId,
    string InputStamp, IEnumerable<SavedStep> Steps, long? LowCopper, long? MidCopper, long? HighCopper);

[EventType("recommendation-generated")]
public record RecommendationGenerated(Guid PlanId, WorkspaceId WorkspaceId, CharacterId? CharacterId, string ActivityKey,
    string Occurrence, string Kind, string ReasonCode, long? ExpectedCopper, int Minutes, string Confidence,
    string ModelVersion, DateTimeOffset EvaluatedAt, DateTimeOffset ValidUntil);

[ReadModel]
[FromEvent<RecommendationGenerated>]
[RemovedWith<WorkspaceItemRemoved>]
public record SavedRecommendation(RecommendationId Id, Guid PlanId, WorkspaceId WorkspaceId, CharacterId? CharacterId,
    string ActivityKey, string Occurrence, string Kind, string ReasonCode, long? ExpectedCopper, int Minutes,
    string Confidence, string ModelVersion, DateTimeOffset EvaluatedAt, DateTimeOffset ValidUntil)
{
    public static ISubject<IEnumerable<SavedRecommendation>> RecordedEvidence(WorkspaceId workspaceId, Guid recommendationId, IReadModels rm) =>
        rm.Observe<SavedRecommendation>(row => row.WorkspaceId == workspaceId && row.Id == new RecommendationId(recommendationId));

    /// <summary>The saved recommendations of one saved plan, so a reader can tell what kind each step was and whose it was.</summary>
    public static ISubject<IEnumerable<SavedRecommendation>> RecommendationsForPlan(WorkspaceId workspaceId, Guid planId, IReadModels rm) =>
        rm.Observe<SavedRecommendation>(row => row.WorkspaceId == workspaceId && row.PlanId == planId);
}

[ReadModel]
[FromEvent<SessionPlanGenerated>]
[RemovedWith<WorkspaceItemRemoved>]
public record SavedSessionPlan(PlanId Id, WorkspaceId WorkspaceId, string MarketKey, string Objective, int AvailableMinutes,
    long ReserveCopper, string ModelVersion, DateTimeOffset EvaluatedAt, DateTimeOffset ValidUntil, Guid? SupersedesPlanId,
    string InputStamp, IEnumerable<SavedStep> Steps, long? LowCopper, long? MidCopper, long? HighCopper)
{
    public static ISubject<IEnumerable<SavedSessionPlan>> PlanHistory(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<SavedSessionPlan>(plan => plan.WorkspaceId == workspaceId);

    public static ISubject<IEnumerable<SavedSessionPlan>> PlansInMarket(WorkspaceId workspaceId, string marketKey, IReadModels rm) =>
        rm.Observe<SavedSessionPlan>(plan => plan.WorkspaceId == workspaceId && plan.MarketKey == marketKey);
}

[Command]
public record GenerateSessionPlan(WorkspaceId WorkspaceId, string MarketKey)
{
    public async Task<IEnumerable<EventForEventSourceId>> Handle(IReadModels rm, TimeProvider clock, IEnumerable<IItemPriceLookup> lookups,
        IVendorPriceLookup vendorPrices, IContentImpactCatalog catalog)
    {
        var advice = await TodayAdvice.AdviceForWorkspace(WorkspaceId, MarketKey, rm, clock, lookups, vendorPrices, catalog);
        var previous = (await rm.Current<SavedSessionPlan>(plan => plan.WorkspaceId == WorkspaceId && plan.MarketKey == MarketKey))
            .OrderByDescending(plan => plan.EvaluatedAt).ThenBy(plan => plan.Id.Value).FirstOrDefault();
        var id = new PlanId(Guid.NewGuid());
        var until = advice.EvaluatedAt.AddHours(6);
        if (advice.Strip.MarketDataAt is { } marketAt && marketAt.AddHours(3) > advice.EvaluatedAt && marketAt.AddHours(3) < until)
        {
            until = marketAt.AddHours(3);
        }
        var events = new List<EventForEventSourceId>();
        var steps = new List<SavedStep>();
        foreach (var step in advice.Plan.Steps)
        {
            var activity = advice.Activities.First(row => row.Key == step.Key);
            var recommendation = new RecommendationId(ObservationIdentifier.For("recommendation", WorkspaceId, id.Value.ToString("N"), activity.Key));
            steps.Add(new(recommendation.Value, activity.Key, step.StartMinute, step.Minutes));
            events.Add(new(recommendation, new RecommendationGenerated(id.Value, WorkspaceId, activity.CharacterId, activity.Key,
                activity.OccurrenceKey, activity.Kind, activity.ReasonCode, activity.Gold?.MidCopper, step.Minutes, activity.Confidence, advice.ModelVersion, advice.EvaluatedAt, until)));
        }
        events.Add(new(id, new SessionPlanGenerated(WorkspaceId, advice.Strip.MarketKey, advice.Preferences.Objective, advice.Plan.AvailableMinutes,
            advice.Preferences.ReserveCopper, advice.ModelVersion, advice.EvaluatedAt, until, previous?.Id.Value, advice.InputStamp,
            steps, advice.Plan.LowCopper, advice.Plan.MidCopper, advice.Plan.HighCopper)));
        return events;
    }

    internal static string Stamp(TodayAdvice advice) => Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
    {
        advice.ModelVersion, advice.Preferences, advice.Strip, advice.Plan, advice.Metrics,
        Actions = advice.Activities.Select(row => new { row.Key, row.OccurrenceKey, row.Eligibility, row.Gold, row.Score, row.IsBookmarked, row.HasStaleInputs })
    })));
}
