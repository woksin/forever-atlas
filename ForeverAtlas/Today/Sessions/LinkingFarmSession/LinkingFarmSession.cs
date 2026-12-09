using System.Reactive.Linq;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events.Constraints;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Today.Sessions.Generate;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Today.Sessions.LinkingFarmSession;

[Command]
public record LinkRecommendationFarmSession(WorkspaceId WorkspaceId, RecommendationId RecommendationId, FarmSessionId FarmSessionId, bool Confirmed)
{
    public Result<EventForEventSourceId[], (ValidationResult?, ValidationResult?, ValidationResult?, ValidationResult?)> Handle(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace,
        [LookUpBy(nameof(RecommendationId))] SavedRecommendation? recommendation,
        [LookUpBy(nameof(RecommendationId))] SavedFarmSessionLink? existing,
        [LookUpBy(nameof(FarmSessionId))] FarmSession? session)
    {
        var workspaceError = FarmSessionEvidenceRules.IsRealWorkspace(workspace, WorkspaceId)
            ? null : ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        var recommendationError = FarmSessionEvidenceRules.IsSavedFarmRecommendation(recommendation, WorkspaceId, RecommendationId)
            ? null : ValidationResult.Error("Choose a saved farming recommendation in this workspace.", [nameof(RecommendationId)]);
        var sessionError = session?.Id == FarmSessionId && FarmSessionEvidenceRules.IsCompatible(recommendation, session)
            ? null : ValidationResult.Error("Choose a finished, non-sample farm session in this workspace with a compatible character and route.", [nameof(FarmSessionId)]);
        var linkError = existing is null || (existing.WorkspaceId == WorkspaceId && existing.FarmSessionId == FarmSessionId)
            ? null : ValidationResult.Error("This recommendation already has a linked farm session.", [nameof(RecommendationId)]);
        if (workspaceError is not null || recommendationError is not null || sessionError is not null || linkError is not null)
            return (workspaceError, recommendationError, sessionError, linkError);

        return existing is null
            ? new EventForEventSourceId[] { new(RecommendationId, new RecommendationFarmSessionLinked(WorkspaceId, FarmSessionId)) }
            : Array.Empty<EventForEventSourceId>();
    }
}

public class LinkRecommendationFarmSessionValidator : CommandValidator<LinkRecommendationFarmSession>
{
    public LinkRecommendationFarmSessionValidator()
    {
        RuleFor(command => command.Confirmed).Equal(true).WithMessage("Confirm the farm session before linking it.");
    }
}

// Keep only the evidence reference. The append constraints arbitrate both identities even when selections race.
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("recommendation-farm-session-linked")]
[Unique("recommendation-farm-session-once", "This recommendation already has a linked farm session.")]
public record RecommendationFarmSessionLinked(
    WorkspaceId WorkspaceId,
    [property: Unique("farm-session-recommendation-once", "This farm session is already linked to a saved recommendation.")] FarmSessionId FarmSessionId);

[ReadModel]
[FromEvent<RecommendationFarmSessionLinked>]
[RemovedWith<WorkspaceItemRemoved>]
[RemovedWith<RecommendationRemovedWithWorkspace>]
public record SavedFarmSessionLink(RecommendationId Id, WorkspaceId WorkspaceId, FarmSessionId FarmSessionId);

public record FarmSessionEvidenceOption(FarmSessionId Id, CharacterId? CharacterId, string? Route, FarmSessionSource Source,
    DateTimeOffset StartedAt, DateTimeOffset? EndedAt)
{
    internal static FarmSessionEvidenceOption From(FarmSession session) =>
        new(session.Id, session.CharacterId, FarmRouteCatalog.Find(session.RouteId)?.Name ?? session.RouteId?.Value,
            session.Source, session.StartedAt, session.EndedAt);
}

public record FarmSessionEvidenceOutcome(FarmSessionEvidenceOption Session, long? ActiveSeconds, long? RecordedNetCashCopper,
    long? EstimatedUnsoldLootCopper, int UnpricedLootLines)
{
    internal static FarmSessionEvidenceOutcome From(FarmSession session)
    {
        var journal = FarmSessionMath.ToView(session);
        // The journal's priced subtotal can be zero when every unsold line is unpriced. Keep that unknown here.
        var hasLootEstimate = journal.UnpricedLootLines == 0 ||
            journal.Loot.Any(line => line.Quantity > line.SoldQuantity && line.UnsoldEstimateCopper is not null);
        return new(FarmSessionEvidenceOption.From(session), journal.ActiveSeconds, session.Cash.Any() ? journal.RealizedNetCopper : null,
            hasLootEstimate ? journal.ProvisionalLootCopper : null, journal.UnpricedLootLines);
    }
}

[ReadModel]
public record FarmSessionEvidenceView(bool IsLinked, FarmSessionEvidenceOutcome? Outcome, IEnumerable<FarmSessionEvidenceOption> EligibleSessions)
{
    public static ISubject<FarmSessionEvidenceView> FarmSessionEvidenceForRecommendation(WorkspaceId workspaceId, RecommendationId recommendationId, IReadModels rm) =>
        Observable.CombineLatest(
            rm.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDeleted && !row.IsDemo),
            rm.Observe<SavedRecommendation>(row => row.WorkspaceId == workspaceId && row.Id == recommendationId && row.Kind == ActivityKinds.Farm),
            rm.Observe<SavedFarmSessionLink>(row => row.WorkspaceId == workspaceId),
            rm.Observe<FarmSession>(row => row.WorkspaceId == workspaceId && !row.IsSample && row.State == FarmSessionState.Ended && row.EndedAt != null),
            (workspaces, recommendations, links, sessions) => Build(workspaces.Any(), recommendations.FirstOrDefault(), links, sessions))
            .AsLiveQuery();

    static FarmSessionEvidenceView Build(bool hasWorkspace, SavedRecommendation? recommendation,
        IEnumerable<SavedFarmSessionLink> links, IEnumerable<FarmSession> sessions)
    {
        if (!hasWorkspace || recommendation is null)
        {
            return new(false, null, []);
        }

        var compatible = sessions.Where(session => FarmSessionEvidenceRules.IsCompatible(recommendation, session));
        if (links.FirstOrDefault(link => link.Id == recommendation.Id) is { } linked)
        {
            var session = compatible.FirstOrDefault(session => session.Id == linked.FarmSessionId);
            return new(true, session is null ? null : FarmSessionEvidenceOutcome.From(session), []);
        }

        var assigned = links.Select(link => link.FarmSessionId).ToHashSet();
        return new(false, null, [.. compatible.Where(session => !assigned.Contains(session.Id))
            .OrderByDescending(session => session.StartedAt).ThenBy(session => session.Id.Value).Select(FarmSessionEvidenceOption.From)]);
    }
}

static class FarmSessionEvidenceRules
{
    internal static bool IsRealWorkspace(WorkspaceContents? workspace, WorkspaceId id) =>
        workspace is { IsDeleted: false, IsDemo: false } && workspace.Id == id && id != WorkspaceId.NotSet;

    internal static bool IsSavedFarmRecommendation(SavedRecommendation? recommendation, WorkspaceId workspaceId, RecommendationId id) =>
        recommendation is { Kind: ActivityKinds.Farm } && recommendation.WorkspaceId == workspaceId && recommendation.Id == id && id.Value != Guid.Empty;

    internal static bool IsCompatible(SavedRecommendation? recommendation, FarmSession? session) =>
        recommendation is not null && session is { IsSample: false, State: FarmSessionState.Ended, EndedAt: not null } &&
        session.Id != FarmSessionId.NotSet && session.WorkspaceId == recommendation.WorkspaceId &&
        (recommendation.CharacterId is null || recommendation.CharacterId == session.CharacterId) &&
        (session.RouteId is null || recommendation.ActivityKey?.Value == $"farming:route:{session.RouteId.Value}");
}
