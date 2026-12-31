using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Mailbox.Expiring;
using ForeverAtlas.Agenda.Mailbox.Waiting;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Staleness;
using ForeverAtlas.Today.Planning;
using RelistWorklist = ForeverAtlas.Market.Auctions.RelistWorklist.RelistWorklist;

namespace ForeverAtlas.Today.LoginRoute;

internal static class LoginRouteReasons
{
    const string AuctionLink = "/market?tab=my-auctions";
    const int LowBagSlots = 5;
    const int PicksPerCharacter = 3;
    static readonly TimeSpan _mailWindow = TimeSpan.FromHours(24);

    public static IEnumerable<LoginCandidate> From(LoginRouteSources sources, DateTimeOffset now, int repairThreshold) =>
        (sources.Timers ?? []).Select(timer => Timer(timer, now)).OfType<LoginCandidate>()
            .Concat((sources.Reminders ?? []).Select(reminder => DueReminder(reminder, now)).OfType<LoginCandidate>())
            .Concat((sources.Mail ?? []).Select(mail => Mail(mail, now)).OfType<LoginCandidate>())
            .Concat(MailboxGold.Summarize(sources.Inbox ?? [], now).Where(mail => mail.Copper?.Value > 0).Select(mail => WaitingGold(mail, now)))
            .Concat((sources.Equipment ?? []).Select(equipment => Repair(equipment, now, repairThreshold)).OfType<LoginCandidate>())
            .Concat((sources.Storage ?? []).Select(capacity => Bags(capacity, now)).OfType<LoginCandidate>())
            .Concat(ActiveAuctions(sources.Auctions ?? [], now))
            .Concat(PassedAuctions(sources.Auctions ?? [], now))
            .Concat(Advice(sources.Advice?.Activities ?? [], now));

    static LoginCandidate? Timer(AgendaTimer timer, DateTimeOffset now)
    {
        if (timer.EffectiveReadyAt is not { } readyAt || readyAt > now) return null;
        var stale = timer.Status == TimerStatus.Stale || now - timer.RecordedAt > StalenessLimits.RecordedTimer;
        if (!CanCheckTimer(timer, stale)) return null;
        var kind = !stale && IsLockout(timer.Kind) ? LoginReasonKind.Reset : TimerKindOf(timer, stale);
        var link = timer.IsProfessionRecord ? $"/professions?character={timer.CharacterId.Value}" : AgendaLink(timer.CharacterId);
        return new(timer.CharacterId, $"timer:{timer.Id.Value}", kind, link, stale ? LoginPriority.Verify : LoginPriority.Due,
            readyAt, timer.RecordedAt, Stale: stale, Label: timer.Label, HasPlayerText: timer.Source == TimerSource.Manual);
    }

    static bool CanCheckTimer(AgendaTimer timer, bool stale) => !timer.HeldBySharedGroup && !timer.SupersededByObserved &&
        (stale || timer.Status is TimerStatus.Ready or TimerStatus.InferredReady);

    static bool IsLockout(TimerKind kind) => kind is TimerKind.RaidLockout or TimerKind.DungeonLockout;

    static LoginReasonKind TimerKindOf(AgendaTimer timer, bool stale) => (timer.Kind == TimerKind.ProfessionCooldown, stale, timer.Status) switch
    {
        (true, true, _) => LoginReasonKind.CheckCooldown,
        (true, false, TimerStatus.InferredReady) => LoginReasonKind.InferredCooldown,
        (true, false, _) => LoginReasonKind.Cooldown,
        (false, true, _) => LoginReasonKind.CheckTimer,
        (false, false, TimerStatus.InferredReady) => LoginReasonKind.InferredTimer,
        _ => LoginReasonKind.Timer
    };

    static LoginCandidate? DueReminder(Reminder reminder, DateTimeOffset now)
    {
        var due = reminder.SnoozedUntil is { } snoozed && snoozed > reminder.DueAt ? snoozed : reminder.DueAt;
        return reminder.CharacterId is { } character && reminder.CompletedAt is null && due <= now
            ? new(character, $"reminder:{reminder.Id.Value}", LoginReasonKind.Reminder, AgendaLink(character), LoginPriority.Due,
                due, reminder.CreatedAt, Label: reminder.Text, HasPlayerText: true)
            : null;
    }

    static LoginCandidate? Mail(AgendaMailExpiry mail, DateTimeOffset now)
    {
        var expiry = mail.EarliestExpiresAt;
        if (expiry - now > _mailWindow) return null;
        var stale = mail.IsStale || LoginRoutePlanner.IsOld(mail.ObservedAt, now);
        var verify = stale || expiry <= now;
        return new(mail.CharacterId, $"mail:{mail.CharacterId.Value}", verify ? LoginReasonKind.CheckMail : LoginReasonKind.Mail,
            AgendaLink(mail.CharacterId), verify ? LoginPriority.Verify : LoginPriority.Expiring, expiry, mail.ObservedAt, Stale: stale);
    }

    static LoginCandidate WaitingGold(MailboxGold mail, DateTimeOffset now)
    {
        var stale = now - mail.ObservedAt > MailExpiryRules.StaleAfter || mail.SoonestExpiry <= now;
        var priority = stale ? LoginPriority.Verify : mail.SoonestExpiry - now <= _mailWindow ? LoginPriority.Expiring : LoginPriority.Upkeep;
        return new(mail.CharacterId, "mailGold", LoginReasonKind.MailGold, $"/characters/{mail.CharacterId.Value}", priority,
            Deadline: mail.SoonestExpiry, EvidenceAt: mail.ObservedAt, Stale: stale) { MailGold = mail };
    }

    static LoginCandidate? Repair(CharacterEquipment character, DateTimeOffset now, int threshold)
    {
        var equipment = character.Equipment;
        if (equipment?.ObservedAt is not { } at || equipment.Completeness == SectionCompleteness.Unknown) return null;
        if (!equipment.Slots.Any(slot => DurabilityPercent(slot) < threshold)) return null;
        var stale = LoginRoutePlanner.IsOld(at, now);
        return new(character.Id, $"repair:{character.Id.Value}", stale ? LoginReasonKind.CheckRepair : LoginReasonKind.Repair,
            AgendaLink(character.Id), stale ? LoginPriority.Verify : LoginPriority.Upkeep, EvidenceAt: at, Stale: stale);
    }

    static double? DurabilityPercent(EquippedItem slot) => slot.DurabilityCurrent is { } current && slot.DurabilityMaximum is > 0 and var max
        ? current * 100.0 / max : null;

    static LoginCandidate? Bags(CharacterStorageCapacity capacity, DateTimeOffset now)
    {
        if (capacity.Bags is not { } bags) return null;
        var (total, free) = BagFamilies.GeneralBagSlots(bags.Slots.Containers);
        if (total is not > 0 || free is null) return null;
        var stale = LoginRoutePlanner.IsOld(bags.ObservedAt, now);
        var verify = stale || bags.ObservedAt is null;
        if (!verify && free > LowBagSlots) return null;
        return new(capacity.Id, "bags", verify ? LoginReasonKind.CheckBags : LoginReasonKind.Bags, "/inventory/storage",
            verify ? LoginPriority.Verify : LoginPriority.Upkeep, EvidenceAt: bags.ObservedAt, Stale: stale,
            FreeSlots: free, TotalSlots: total);
    }

    static IEnumerable<LoginCandidate> ActiveAuctions(IEnumerable<OwnAuction> auctions, DateTimeOffset now) =>
        auctions.Select(auction => ActiveAuction(auction, now)).OfType<LoginCandidate>().GroupBy(reason => reason.CharacterId)
            .Select(group => group.OrderBy(reason => reason.Priority).ThenBy(reason => reason.Deadline ?? DateTimeOffset.MaxValue).First());

    static LoginCandidate? ActiveAuction(OwnAuction auction, DateTimeOffset now)
    {
        var listing = auction.Listing;
        if (listing.IsDemo || listing.ExpiresAt <= now) return null;
        if (listing.ObservedAt is not { } at || !AuctionComparisonRules.IsRecent(at, now)) return null;
        if (listing.ExpiresAt - now <= StalenessLimits.MarketFresh)
            return new(listing.CharacterId, "auctions", LoginReasonKind.ExpiringAuctions, AuctionLink, LoginPriority.Expiring, listing.ExpiresAt, at);
        return auction.Comparison == AuctionComparison.Undercut && auction.Ask is { } ask && AuctionComparisonRules.IsRecent(ask.ObservedAt, now)
            ? new(listing.CharacterId, "auctions", LoginReasonKind.UndercutAuctions, AuctionLink, LoginPriority.Due,
                listing.ExpiresAt, at, ask.ObservedAt)
            : null;
    }

    static IEnumerable<LoginCandidate> PassedAuctions(IEnumerable<OwnAuction> auctions, DateTimeOffset now) =>
        auctions.Where(auction => !auction.Listing.IsDemo && RelistWorklist.ReasonFor(auction, now) == RelistWorklist.ScheduledEndPassed)
            .Select(auction => auction.Listing)
            .Select(listing => (Listing: listing, Stale: listing.ObservedAt is not { } at || !AuctionComparisonRules.IsRecent(at, now)))
            .GroupBy(row => row.Listing.CharacterId)
            .Select(group => group.OrderBy(row => row.Stale).ThenByDescending(row => row.Listing.ExpiresAt).First())
            .Select(row => new LoginCandidate(row.Listing.CharacterId, "passed-auctions", LoginReasonKind.PassedAuctions, AuctionLink,
                row.Stale ? LoginPriority.Verify : LoginPriority.Due, EvidenceAt: row.Listing.ObservedAt, Stale: row.Stale,
                SomeUndated: row.Listing.ObservedAt is null, DisplayAt: row.Listing.ExpiresAt));

    static IEnumerable<LoginCandidate> Advice(IEnumerable<RankedActivity> activities, DateTimeOffset now) =>
        activities.Where(activity => activity.CharacterId is not null && activity.Kind is not (ActivityKinds.Cooldown or ActivityKinds.Timer or ActivityKinds.Reminder) &&
                activity.Eligibility != "blocked" && string.IsNullOrEmpty(activity.SupersededByKey))
            .GroupBy(activity => activity.CharacterId!).SelectMany(group => group.Take(PicksPerCharacter))
            .Select(activity => TodayPick(activity, activity.CharacterId!, now));

    static LoginCandidate TodayPick(RankedActivity activity, CharacterId character, DateTimeOffset now)
    {
        var evidence = activity.Evidence.ToArray();
        var oldest = evidence.Min(reference => reference.ObservedAt);
        var newest = evidence.Max(reference => reference.ObservedAt);
        var stale = activity.HasStaleInputs || LoginRoutePlanner.IsOld(oldest, now);
        var eligibility = stale ? "verify-first" : activity.Eligibility;
        var mailCollection = activity.MailCollection is not null && !string.IsNullOrEmpty(activity.CharacterName);
        var link = $"/today?character={character.Value}&evidence={Uri.EscapeDataString(activity.Key)}";
        return new(character, $"pick:{activity.Key}", LoginReasonKind.TodayPick, link,
            eligibility == "eligible" ? LoginPriority.TodayPick : LoginPriority.Verify, EvidenceAt: oldest, OtherObservedAt: newest,
            Stale: stale, SomeUndated: oldest is not null && evidence.Any(reference => reference.ObservedAt is null),
            UsesFixture: evidence.Any(reference => reference.IsFixture), Label: mailCollection ? activity.CharacterName : activity.Title.Text,
            HasPlayerText: activity.HasPlayerText, AdviceRank: activity.Rank, AdviceMinutes: activity.Minutes, Eligibility: eligibility,
            IsMailCollection: mailCollection) { Title = activity.Title, InstanceCap = activity.InstanceCap };
    }

    static string AgendaLink(CharacterId character) => $"/agenda?character={character.Value}";
}
