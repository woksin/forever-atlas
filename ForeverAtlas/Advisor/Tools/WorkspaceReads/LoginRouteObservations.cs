using ForeverAtlas.Agenda.Instances;
using ForeverAtlas.Today.LoginRoute;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    public async Task<LoginRouteObservation> LoginRoute(WorkspaceToolScope scope, string marketKey, int repairThreshold, int page, CancellationToken token)
    {
        var route = await First(LoginRoutePlan.LoginRouteInWorkspace(scope.WorkspaceId, marketKey, repairThreshold,
            _models, _clock, _prices, _vendorPrices, _contentCatalog, allowSharedMarket: false, _snapshots), token);
        return new(route.AvailableMinutes, route.UnavailableSources, Observations(route.Stops.Select(RouteStop), page,
            new("Forever Atlas Today login route", route.AsOf)));
    }

    static LoginStopObservation RouteStop(LoginRouteStop stop) => new(stop.CharacterId, Clip(stop.Name), stop.IsDemo,
        stop.VerifyOnly, stop.Stale, stop.LowMinutes, stop.HighMinutes, stop.Fits, stop.Reasons.Length,
        [.. stop.Reasons.Take(PageSize).Select(RouteReason)]);

    static LoginReasonObservation RouteReason(LoginRouteReason reason) => new(reason.Kind.ToString(), reason.At, reason.Verify,
        reason.Stale, reason.SomeUndated, reason.UsesFixture, reason.HasPlayerText ? null : ClipText(reason.Label),
        reason.FreeSlots, reason.TotalSlots, reason.Eligibility, reason.IsMailCollection, reason.OldestObservedAt,
        reason.NewestObservedAt, reason.OldestAgeSeconds, reason.NewestAgeSeconds) { InstanceCap = reason.InstanceCap };
}

internal sealed record LoginRouteObservation(int? AvailableMinutes, string[] UnavailableSources, ObservationPage<LoginStopObservation> Stops);
internal sealed record LoginStopObservation(Guid CharacterId, string Name, bool IsDemo, bool VerifyOnly, bool Stale, int LowMinutes,
    int HighMinutes, bool? Fits, int ReasonCount, LoginReasonObservation[] Reasons);
internal sealed record LoginReasonObservation(string Kind, DateTimeOffset? At, bool Verify, bool Stale, bool SomeUndated,
    bool UsesFixture, string? Label, int? FreeSlots, int? TotalSlots, string? Eligibility, bool IsMailCollection,
    DateTimeOffset? OldestObservedAt, DateTimeOffset? NewestObservedAt, double? OldestAgeSeconds, double? NewestAgeSeconds)
{
    public InstanceCapEstimate? InstanceCap { get; init; }
}
