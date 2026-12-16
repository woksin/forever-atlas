using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Routes.LinkingSession;
using ForeverAtlas.Farming.Sessions.Ending;
using ForeverAtlas.Farming.Sessions.Logging;
using ForeverAtlas.Farming.Sessions.Noting;
using ForeverAtlas.Farming.Sessions.Pausing;
using ForeverAtlas.Farming.Sessions.RecordingCost;
using ForeverAtlas.Farming.Sessions.RecordingGold;
using ForeverAtlas.Farming.Sessions.RecordingLoot;
using ForeverAtlas.Farming.Sessions.RecordingSale;
using ForeverAtlas.Farming.Sessions.Repricing;
using ForeverAtlas.Farming.Sessions.Resuming;
using ForeverAtlas.Farming.Sessions.SettingReputationGoal;
using ForeverAtlas.Farming.Sessions.Starting;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Farming.Sessions.Journal;

public record FarmLootReceipt(string SourceKind, int Quantity);

public record FarmLootLine(int ItemId, string ItemName, int Quantity, int SoldQuantity)
{
    public FarmLootReceipt[]? ConfirmedReceipts { get; init; }

    internal FarmLootLine Record(FarmLootRecorded recorded, bool addon)
    {
        var line = this with { Quantity = Quantity + recorded.Quantity };
        if (!addon || recorded.SourceKind is null) return line;

        var kind = LootSourceKind.Normalize(recorded.SourceKind);
        var receipts = ConfirmedReceipts ?? [];
        return line with
        {
            ConfirmedReceipts = receipts.Any(receipt => receipt.SourceKind == kind)
                ? [.. receipts.Select(receipt => receipt.SourceKind == kind ? receipt with { Quantity = receipt.Quantity + recorded.Quantity } : receipt)]
                : [.. receipts, new(kind, recorded.Quantity)]
        };
    }
}

/// <summary>
/// A realized cash movement of a session. The amount is a magnitude; the kind says whether it came in or went out.
/// </summary>
public record FarmCashLine(
    FarmCashKind Kind,
    Copper Amount,
    DateTimeOffset At,
    FarmCostCategory? CostCategory = null,
    FarmSaleChannel? Channel = null,
    int? ItemId = null,
    int? Quantity = null,
    string? Description = null);

public record FarmSessionNote(DateTimeOffset At, string Text);

public record FarmSessionValuation(DateTimeOffset ValuedAt, LootValuation Valuation);

/// <summary>
/// The recorded facts of one farm session. Totals and rates are derived when it is read.
/// </summary>
[ReadModel]
public record FarmSession(
    FarmSessionId Id,
    WorkspaceId WorkspaceId,
    CharacterId? CharacterId,
    FarmRouteId? RouteId,
    FarmSessionSource Source,
    FarmSessionState State,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    DateTimeOffset? PausedAt,
    long InactiveSeconds,
    IEnumerable<FarmLootLine> Loot,
    IEnumerable<FarmCashLine> Cash,
    IEnumerable<FarmSessionNote> Notes,
    FarmSessionValuation? ValuationAtEnd = null,
    FarmSessionValuation? LatestValuation = null,
    bool IsSample = false)
{
    public FactionKey? ReputationGoalFaction { get; init; }

    public ObservedCoinMovement? CoinMovement { get; init; }

    public Guid? AuthoredRouteVersionId { get; init; }

    public FarmLootCapture? LootCapture { get; init; }

    public static FarmSession? Reduce(FarmSessionCoinMovementObserved observed, FarmSession? current) =>
        current is null ? null : current with { CoinMovement = observed.Movement };

    public static FarmSession? Reduce(FarmSessionRouteVersionLinked linked, FarmSession? current) =>
        current is null ? null : current with { AuthoredRouteVersionId = linked.RouteVersionId };

    public static FarmSession? Reduce(WorkspaceItemRemoved removed, FarmSession? current) => null;
    public static FarmSession? Reduce(FarmSessionRemovedWithWorkspace removed, FarmSession? current) => null;

    public static FarmSession Reduce(FarmSessionStarted started, FarmSession? current, EventContext context) =>
        current ?? new(
            new FarmSessionId(Guid.Parse(context.EventSourceId.Value)),
            started.WorkspaceId,
            started.CharacterId,
            started.RouteId,
            started.Source,
            FarmSessionState.Active,
            context.Occurred,
            null,
            null,
            0,
            [],
            [],
            [],
            IsSample: started.IsSample);

    public static FarmSession? Reduce(FarmSessionPaused paused, FarmSession? current, EventContext context) =>
        current is { State: FarmSessionState.Active }
            ? current with { State = FarmSessionState.Paused, PausedAt = context.Occurred }
            : current;

    public static FarmSession? Reduce(FarmSessionResumed resumed, FarmSession? current, EventContext context) =>
        current is { State: FarmSessionState.Paused }
            ? current with
            {
                State = FarmSessionState.Active,
                PausedAt = null,
                InactiveSeconds = current.InactiveSeconds + SecondsSincePause(current, context.Occurred)
            }
            : current;

    public static FarmSession? Reduce(FarmSessionInactiveTimeReported reported, FarmSession? current) =>
        current is null ? null : current with { InactiveSeconds = current.InactiveSeconds + Math.Max(0, reported.Seconds) };

    public static FarmSession? Reduce(FarmSessionEnded ended, FarmSession? current, EventContext context) =>
        End(current, context.Occurred, new(context.Occurred, ended.Valuation));

    public static FarmSession? Reduce(FarmSessionEndedWithoutValuation ended, FarmSession? current, EventContext context) =>
        End(current is { State: not FarmSessionState.Ended, Source: FarmSessionSource.AddonTelemetry }
            ? current with { LootCapture = ended.LootCapture } : current, context.Occurred, null);

    public static FarmSession? Reduce(FarmSessionLootRepriced repriced, FarmSession? current, EventContext context) =>
        current is null ? null : current with { LatestValuation = new(context.Occurred, repriced.Valuation) };

    public static FarmSession? Reduce(FarmLootRecorded recorded, FarmSession? current)
    {
        if (current is null)
        {
            return null;
        }

        var addon = current.Source == FarmSessionSource.AddonTelemetry;
        return current with
        {
            Loot = current.Loot.Any(line => line.ItemId == recorded.ItemId)
                ? [.. current.Loot.Select(line => line.ItemId == recorded.ItemId ? line.Record(recorded, addon) : line)]
                : [.. current.Loot, new FarmLootLine(recorded.ItemId, recorded.ItemName, 0, 0).Record(recorded, addon)]
        };
    }

    public static FarmSession? Reduce(FarmLootSold sold, FarmSession? current, EventContext context) =>
        current is null ? null : current with
        {
            Loot = [.. current.Loot.Select(line => line.ItemId == sold.ItemId
                ? line with { SoldQuantity = Math.Min(line.Quantity, line.SoldQuantity + sold.Quantity) }
                : line)],
            Cash = [.. current.Cash, new FarmCashLine(FarmCashKind.Sale, sold.NetProceeds, context.Occurred, Channel: sold.Channel, ItemId: sold.ItemId, Quantity: sold.Quantity)]
        };

    public static FarmSession? Reduce(FarmRawGoldRecorded recorded, FarmSession? current, EventContext context) =>
        current is null ? null : current with
        {
            Cash = [.. current.Cash, new FarmCashLine(FarmCashKind.RawGold, recorded.Amount, context.Occurred)]
        };

    public static FarmSession? Reduce(FarmCostRecorded recorded, FarmSession? current, EventContext context) =>
        current is null ? null : current with
        {
            Cash = [.. current.Cash, new FarmCashLine(FarmCashKind.Cost, recorded.Amount, context.Occurred, recorded.Category, Description: recorded.Description)]
        };

    public static FarmSession? Reduce(FarmSessionNoteAdded added, FarmSession? current, EventContext context) =>
        current is null ? null : current with { Notes = [.. current.Notes, new FarmSessionNote(context.Occurred, added.Text)] };

    public static FarmSession? Reduce(FarmSessionNoteRemoved removed, FarmSession? current) =>
        current is null ? null : current with { Notes = [.. current.Notes.Where((_, index) => index != removed.Index)] };

    public static FarmSession? Reduce(FarmSessionReputationGoalSet set, FarmSession? current) =>
        current is null ? null : current with { ReputationGoalFaction = set.Faction };

    static FarmSession? End(FarmSession? current, DateTimeOffset occurred, FarmSessionValuation? valuation) =>
        current is null or { State: FarmSessionState.Ended }
            ? current
            : current with
            {
                State = FarmSessionState.Ended,
                EndedAt = occurred,
                PausedAt = null,
                InactiveSeconds = current.InactiveSeconds + SecondsSincePause(current, occurred),
                ValuationAtEnd = valuation,
                LatestValuation = valuation
            };

    static long SecondsSincePause(FarmSession session, DateTimeOffset now) =>
        session.PausedAt is { } pausedAt ? Math.Max(0, (long)(now - pausedAt).TotalSeconds) : 0;
}

public record FarmLootView(
    int ItemId,
    string ItemName,
    int Quantity,
    int SoldQuantity,
    LootValueBasis Basis,
    long? UnitEstimateCopper,
    long? UnsoldEstimateCopper);

/// <summary>
/// A running manual session's recorded net cash plus any unsold loot priced by the current sample table.
/// </summary>
public record RunningFarmYield(long? GainedCopper, bool IncludesSamplePrices, bool ExcludesUnpricedLoot, long MinimumRateSeconds);

/// <summary>
/// A session as the journal shows it. Realized figures come only from recorded cash; provisional figures are
/// estimates of unsold loot and are null while unknown. The journal's result rates exist only for ended sessions.
/// </summary>
[ReadModel]
public record FarmSessionView(
    FarmSessionId Id,
    WorkspaceId WorkspaceId,
    CharacterId? CharacterId,
    FarmRouteId? RouteId,
    string? RouteName,
    FarmSessionSource Source,
    FarmSessionState State,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    DateTimeOffset? PausedAt,
    long InactiveSeconds,
    long? ActiveSeconds,
    IEnumerable<FarmLootView> Loot,
    IEnumerable<FarmCashLine> Cash,
    IEnumerable<FarmSessionNote> Notes,
    long RawGoldCopper,
    long SalesCopper,
    long CostsCopper,
    long RealizedNetCopper,
    long? ProvisionalLootCopper,
    int UnpricedLootLines,
    long? ValuedAtEndCopper,
    DateTimeOffset? ValuedAtEndAt,
    DateTimeOffset? LatestValuedAt,
    string? PriceTableVersion,
    long? RealizedCopperPerHour,
    long? ExpectedCopperPerHour,
    bool IsSample = false)
{
    public ObservedCoinMovement? CoinMovement { get; init; }

    public Guid? AuthoredRouteVersionId { get; init; }

    public RunningFarmYield? RunningYield { get; init; }

    public static ISubject<IEnumerable<FarmSessionView>> SessionsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<FarmSession>(session => session.WorkspaceId == workspaceId)
            .Select(sessions => sessions.Select(FarmSessionMath.ToView).OrderByDescending(session => session.StartedAt).ToArray().AsEnumerable())
            .AsLiveQuery();
}

/// <summary>
/// Derives totals, loot estimates and rates from a session's recorded facts.
/// </summary>
public static class FarmSessionMath
{
    // Below one active minute a per-hour rate is noise.
    const long ShortestRatedSeconds = 60;

    public static FarmSessionView ToView(FarmSession session)
    {
        var loot = session.Loot.Select(line => LootView(line, session.LatestValuation?.Valuation)).ToArray();
        var rawGold = Sum(session, FarmCashKind.RawGold);
        var sales = Sum(session, FarmCashKind.Sale);
        var costs = Sum(session, FarmCashKind.Cost);
        var realized = rawGold + sales - costs;
        var valued = session.LatestValuation is not null;
        long? provisional = valued ? loot.Sum(line => line.UnsoldEstimateCopper ?? 0) : null;
        var activeSeconds = ActiveSeconds(session);
        var rated = activeSeconds >= ShortestRatedSeconds;
        var realizedRate = rated ? KnownRealizedRate(session, realized, activeSeconds!.Value) : null;

        return new(
            session.Id,
            session.WorkspaceId,
            session.CharacterId,
            session.RouteId,
            FarmRouteCatalog.Find(session.RouteId)?.Name,
            session.Source,
            session.State,
            session.StartedAt,
            session.EndedAt,
            session.PausedAt,
            session.InactiveSeconds,
            activeSeconds,
            loot,
            session.Cash,
            session.Notes,
            rawGold,
            sales,
            costs,
            realized,
            provisional,
            loot.Count(line => line.Quantity > line.SoldQuantity && line.Basis == LootValueBasis.Unknown),
            session.ValuationAtEnd is null ? null : ValueAll(session, session.ValuationAtEnd.Valuation),
            session.ValuationAtEnd?.ValuedAt,
            session.LatestValuation?.ValuedAt,
            session.LatestValuation?.Valuation.PriceTableVersion,
            realizedRate,
            rated && provisional is not null ? PerHour(realized + provisional.Value, activeSeconds!.Value) : null,
            session.IsSample)
        {
            CoinMovement = session.CoinMovement,
            AuthoredRouteVersionId = session.AuthoredRouteVersionId,
            RunningYield = RunningYield(session, realized)
        };
    }

    static RunningFarmYield? RunningYield(FarmSession session, long realized)
    {
        if (session is not { Source: FarmSessionSource.Manual, State: FarmSessionState.Active or FarmSessionState.Paused, IsSample: false }) return null;

        var unsold = session.Loot.Where(line => line.Quantity > line.SoldQuantity).ToArray();
        var valuation = LootValuation.AgainstReferenceTable(unsold.Select(line => line.ItemId));
        var loot = unsold.Select(line => LootView(line, valuation)).ToArray();
        var includesSamplePrices = loot.Any(line => line.UnsoldEstimateCopper.HasValue);
        long? gained = includesSamplePrices || session.Cash.Any() ? realized + loot.Sum(line => line.UnsoldEstimateCopper ?? 0) : null;
        return new(gained, includesSamplePrices, loot.Any(line => line.Basis == LootValueBasis.Unknown), ShortestRatedSeconds);
    }

    internal static bool CanLinkToReputationGoal(FarmSession session) =>
        session is { IsSample: false, CharacterId: not null, State: FarmSessionState.Ended } &&
        session.EndedAt is { } end && end > session.StartedAt && ActiveSeconds(session) >= ShortestRatedSeconds;

    internal static long? ActiveSeconds(FarmSession session) => session.EndedAt is { } endedAt
        ? Math.Max(0, (long)(endedAt - session.StartedAt).TotalSeconds - session.InactiveSeconds)
        : null;

    internal static long? RecordedRealizedRate(FarmSession session) =>
        ActiveSeconds(session) is { } seconds && seconds >= ShortestRatedSeconds && session.Cash.Any()
            ? PerHour(Sum(session, FarmCashKind.RawGold) + Sum(session, FarmCashKind.Sale) - Sum(session, FarmCashKind.Cost), seconds)
            : null;

    static long? KnownRealizedRate(FarmSession session, long realized, long activeSeconds) =>
        session.Source == FarmSessionSource.LootAppraiserReloaded && !session.Cash.Any() ? null : PerHour(realized, activeSeconds);

    static long Sum(FarmSession session, FarmCashKind kind) =>
        session.Cash.Where(line => line.Kind == kind).Sum(line => line.Amount.Value);

    static long PerHour(long copper, long seconds) => (long)Math.Round(copper * 3600m / seconds);

    static FarmLootView LootView(FarmLootLine line, LootValuation? valuation)
    {
        var (basis, unit) = UnitEstimate(line.ItemId, valuation);
        return new(line.ItemId, line.ItemName, line.Quantity, line.SoldQuantity, basis, unit,
            unit * Math.Max(0, line.Quantity - line.SoldQuantity));
    }

    // What all loot of the session, sold or not, was estimated at by one valuation.
    static long ValueAll(FarmSession session, LootValuation valuation) =>
        session.Loot.Sum(line => (UnitEstimate(line.ItemId, valuation).Unit ?? 0) * line.Quantity);

    // A market reference outranks the vendor price; neither known leaves the item unpriced.
    internal static (LootValueBasis Basis, long? Unit) UnitEstimate(int itemId, LootValuation? valuation) =>
        valuation?.Prices.FirstOrDefault(price => price.ItemId == itemId) switch
        {
            { ReferenceUnit: { } reference } => (LootValueBasis.ReferenceEstimate, (long?)reference.Value),
            { VendorUnit: { } vendor } => (LootValueBasis.VendorPrice, (long?)vendor.Value),
            _ => (LootValueBasis.Unknown, (long?)null)
        };
}
