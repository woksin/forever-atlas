using System.Reactive.Linq;
using ForeverAtlas.Agenda.Instances;
using ForeverAtlas.Agenda.Instances.Observing;
using ForeverAtlas.Agenda.Instances.Tracking;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Mailbox.Expiring;
using ForeverAtlas.Agenda.Mailbox.Waiting;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Characters.Travel.Hearth;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Availability.Listing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Reservations.Listing;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Localization;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Sources.Health;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Today.Actions.Listing;
using ForeverAtlas.Today.Advice.Current;
using ForeverAtlas.Today.Preferences.Setting;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.LoginRoute;

/// <summary>A read-only route over retained workspace evidence. Unavailable sources are not empty sources.</summary>
[ReadModel]
public record LoginRoutePlan(DateTimeOffset AsOf, int? AvailableMinutes, LoginRouteStop[] Stops, string[] UnavailableSources)
{
    public const int DefaultRepairThreshold = 25;
    static readonly TimeSpan _refreshInterval = TimeSpan.FromMinutes(1);
    static readonly TimeSpan _initialReadLimit = TimeSpan.FromSeconds(4);

    public static ISubject<LoginRoutePlan> LoginRouteInWorkspace(WorkspaceId workspaceId, MarketKey? marketKey, int repairThreshold,
        IReadModels models, TimeProvider clock, IEnumerable<IItemPriceLookup> prices, IVendorPriceLookup vendorPrices, IContentImpactCatalog catalog, AccountSnapshots? snapshots = null) =>
        LoginRouteInWorkspace(workspaceId, marketKey?.Value ?? string.Empty, repairThreshold, models, clock, prices, vendorPrices, catalog, allowSharedMarket: true, snapshots);

    internal static ISubject<LoginRoutePlan> LoginRouteInWorkspace(WorkspaceId workspaceId, string marketKey, int repairThreshold,
        IReadModels models, TimeProvider clock, IEnumerable<IItemPriceLookup> prices, IVendorPriceLookup vendorPrices, IContentImpactCatalog catalog,
        bool allowSharedMarket, AccountSnapshots? snapshots = null) =>
        Observe(workspaceId, marketKey, repairThreshold, models, clock, prices, vendorPrices, catalog, allowSharedMarket, snapshots).AsLiveQuery();

    static IObservable<LoginRoutePlan> Observe(WorkspaceId workspaceId, string marketKey, int repairThreshold,
        IReadModels models, TimeProvider clock, IEnumerable<IItemPriceLookup> prices, IVendorPriceLookup vendorPrices, IContentImpactCatalog catalog,
        bool allowSharedMarket, AccountSnapshots? snapshots)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet)
            return Observable.Return(new LoginRoutePlan(clock.GetUtcNow(), null, [], []));

        var roster = Read(() => CharacterDirectoryEntry.CharactersInWorkspace(workspaceId, models));
        return roster.Publish(characters => Observable.CombineLatest(
            characters,
            Read(() => AgendaTimer.TimersInWorkspace(workspaceId, models, clock)),
            Read(() => Reminder.RemindersInWorkspace(workspaceId, models)),
            Read(() => AgendaMailExpiry.MailExpiriesInWorkspace(workspaceId, models, clock)),
            Read(() => CharacterEquipment.EquipmentInWorkspace(workspaceId, models)),
            Read(() => CharacterStorageCapacity.StorageCapacityInWorkspace(workspaceId, models)),
            Read(() => OwnAuction.ObserveComparedListings(workspaceId, models, clock, includeEnded: true, allowSharedMarket: allowSharedMarket).Select(snapshot => snapshot.Auctions)),
            ObserveAdvice(characters, workspaceId, models,
                () => TodayAdvice.AdviceForWorkspace(workspaceId, marketKey, models, clock, prices, vendorPrices, catalog, allowSharedMarket, snapshots)),
            (entries, timers, reminders, mail, equipment, storage, auctions, advice) => new LoginRouteSources(entries, timers,
                reminders, mail, equipment, storage, auctions, advice))
            .CombineLatest(Read(() => CharacterHearth.ObserveWorkspace(workspaceId, models)), (sources, hearth) => sources with { Hearth = hearth })
            .CombineLatest(Read(() => models.Observe<CharacterObservedMail>(mail => mail.WorkspaceId == workspaceId)),
                (sources, inbox) => sources with { Inbox = inbox })
            .Select(sources => LoginRoutePlanner.Plan(sources, clock.GetUtcNow(), Math.Clamp(repairThreshold, 0, 100))));
    }

    static IObservable<T?> Read<T>(Func<IObservable<T>> source) where T : class =>
        Observable.Defer(source).Timeout(Observable.Timer(_initialReadLimit), _ => Observable.Never<long>())
            .OrUnavailable().DefaultIfEmpty();

    static IObservable<TodayAdvice?> ObserveAdvice(IObservable<IEnumerable<CharacterDirectoryEntry>?> entries, WorkspaceId workspaceId,
        IReadModels models, Func<Task<TodayAdvice>> read) => Observable.Merge(
            Observable.Interval(_refreshInterval),
            Changes(entries),
            Changes(Read(() => CharacterProfessionRecords.ProfessionRecordsInWorkspace(workspaceId, models))),
            Changes(Read(() => ItemReserve.ReservesInWorkspace(workspaceId, models))),
            Changes(Read(() => WorkspaceAvailabilityPolicy.PolicyInWorkspace(workspaceId, models))),
            Changes(Read(() => models.Observe<InstanceEntryLog>(log => log.WorkspaceId == workspaceId))),
            Changes(Read(() => models.Observe<CharacterInstanceEntries>(row => row.WorkspaceId == workspaceId))),
            Changes(Read(() => ActivityState.ActivityStatesInWorkspace(workspaceId, models))),
            Changes(Read(() => SourceHealth.AllSourceHealth(models))),
            Changes(Read(() => PlanningPreferences.PreferencesForWorkspace(workspaceId, models))))
        .Throttle(TimeSpan.FromMilliseconds(50)).StartWith(0L)
        .Select(_ => Read(() => Observable.FromAsync(read))).Switch();

    static IObservable<long> Changes<T>(IObservable<T> source) => source.Skip(1).Select(_ => 0L);
}

internal sealed record LoginRouteSources(IEnumerable<CharacterDirectoryEntry>? Roster, IEnumerable<AgendaTimer>? Timers,
    IEnumerable<Reminder>? Reminders, IEnumerable<AgendaMailExpiry>? Mail, IEnumerable<CharacterEquipment>? Equipment,
    IEnumerable<CharacterStorageCapacity>? Storage, OwnAuction[]? Auctions, TodayAdvice? Advice)
{
    internal IEnumerable<CharacterHearth>? Hearth { get; init; }
    internal IEnumerable<CharacterObservedMail>? Inbox { get; init; }

    public string[] Unavailable =>
        [.. new (object? Read, string Source)[] { (Roster, "roster"), (Timers, "timers"), (Reminders, "reminders"), (Mail, "mail"),
            (Equipment, "equipment"), (Storage, "storage"), (Auctions, "auctionRelists"), (Advice, "todayAdvice") }
            .Where(source => source.Read is null).Select(source => source.Source)];
}

public record LoginRouteStop(Guid CharacterId, string Name, bool IsDemo, bool VerifyOnly, bool Stale, int LowMinutes,
    int HighMinutes, bool? Fits, LoginRouteReason[] Reasons)
{
    public ExportedHearth? Hearth { get; init; }
}

/// <summary>Structured reason data; labels and dates can be formatted by the caller without re-ranking.</summary>
public record LoginRouteReason(string Key, LoginReasonKind Kind, string Link, DateTimeOffset? At, DateTimeOffset? EvidenceAt,
    DateTimeOffset? OldestObservedAt, DateTimeOffset? NewestObservedAt, double? OldestAgeSeconds, double? NewestAgeSeconds,
    bool Verify, bool Stale, bool SomeUndated, bool UsesFixture, string? Label, bool HasPlayerText, int? FreeSlots, int? TotalSlots,
    string? Eligibility, bool IsMailCollection)
{
    /// <summary>The title of a suggestion with its key and values, so the page can show it in the chosen language. <see cref="Label"/> stays English.</summary>
    public EvidenceNote? Title { get; init; }
    public InstanceCapEstimate? InstanceCap { get; init; }
    public MailboxGold? MailGold { get; init; }
}
