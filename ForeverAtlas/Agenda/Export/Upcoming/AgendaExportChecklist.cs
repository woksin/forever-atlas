using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Mailbox.Expiring;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Staleness;
using ForeverAtlas.Today.Advice.Current;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Agenda.Export.Upcoming.AgendaExportEvidence;

namespace ForeverAtlas.Agenda.Export.Upcoming;

internal sealed record AgendaChecklistRow(string Kind, long? EvidenceAt, bool Stale,
    string? Label = null, long? At = null, int? Free = null, int? Total = null);

// Wire counterpart of Characters/LoginChecklist/loginChecklistRows.ts. Carry evidence, not completion state.
internal sealed class AgendaExportChecklist(AgendaExportEvidence evidence, IReadOnlySet<CharacterId> characters, DateTimeOffset now)
{
    const int LowBagSlots = 5;
    const int TopPicks = 3;

    internal async Task<ILookup<CharacterId, AgendaChecklistRow>> Load(
        IReadModels models, WorkspaceId workspace, TodayAdvice advice, int repairThreshold)
    {
        var equipment = (await LinkedObservations.Current(workspace, models)).Where(row => row.Equipment is not null);
        var capacity = await models.Current<CharacterStorageCapacity>(row => row.WorkspaceId == workspace);
        var mail = MailExpiryRules.ToAgenda(evidence.Mail, now)
            .Where(row => row.ObservedAt <= now && (row.IsStale || row.EarliestExpiresAt <= now.AddHours(24)))
            .Where(row => row.EarliestExpiresAt.ToUnixTimeSeconds() > 0)
            .Select(row => (row.CharacterId, new AgendaChecklistRow("mail", EvidenceTime(row.ObservedAt, now), row.IsStale,
                At: row.EarliestExpiresAt.ToUnixTimeSeconds())));
        var reminders = evidence.Reminders.Where(row => row.CharacterId is not null && ReminderDueAt(row) <= now)
            .OrderBy(ReminderDueAt).ThenBy(row => row.Text, StringComparer.Ordinal)
            .Select(row => (row.CharacterId!, new AgendaChecklistRow("reminder", EvidenceTime(row.CreatedAt, now), Old(row.CreatedAt, now),
                Plain(row.Text, 180, "Reminder"))));
        var repairs = equipment.Where(row => characters.Contains(row.Id) && NeedsRepair(row.Equipment, repairThreshold))
            .Select(row => (row.Id, new AgendaChecklistRow("repair", EvidenceTime(row.Equipment!.ObservedAt, now), Old(row.Equipment!.ObservedAt, now))));
        var capacityByCharacter = capacity.ToDictionary(row => row.Id, row => row.Bags);
        var bags = characters.Select(id => (id, BagSpace(capacityByCharacter.GetValueOrDefault(id), now))).Where(row => row.Item2 is not null)
            .Select(row => (row.id, row.Item2!));
        var timers = evidence.Timers.Where(timer => !timer.HeldBySharedGroup && !timer.SupersededByObserved)
            .Where(timer => timer.Status is TimerStatus.Ready or TimerStatus.InferredReady or TimerStatus.Stale || Old(timer.RecordedAt, now))
            .OrderBy(timer => timer.EffectiveReadyAt).ThenBy(timer => timer.Label, StringComparer.Ordinal)
            .Select(timer => (timer.CharacterId, Timer(timer, now)));
        return mail.Concat(repairs).Concat(bags).Concat(reminders).Concat(timers).Concat(Picks(advice, now))
            .ToLookup(row => row.Item1, row => row.Item2);
    }

    static bool Old(DateTimeOffset? date, DateTimeOffset now) => date is { } at && now - at > StalenessLimits.RecordedTimer;

    static AgendaChecklistRow Timer(AgendaTimer timer, DateTimeOffset now)
    {
        var kind = timer.Kind == TimerKind.ProfessionCooldown ? "cooldown" : "timer";
        if (timer.Status == TimerStatus.InferredReady) kind += "-inferred";
        return new(kind, EvidenceTime(timer.RecordedAt, now), timer.Status == TimerStatus.Stale || Old(timer.RecordedAt, now),
            Plain(timer.Label, 180, "Timer"));
    }

    static bool NeedsRepair(EquipmentSection? equipment, int threshold) =>
        equipment is { ObservedAt: not null, Completeness: not SectionCompleteness.Unknown } &&
        equipment.Slots.Any(slot => slot is { DurabilityCurrent: >= 0, DurabilityMaximum: > 0 } &&
            slot.DurabilityCurrent!.Value * 100L < slot.DurabilityMaximum!.Value * (long)threshold);

    static AgendaChecklistRow? BagSpace(DatedStorageCapacity? bags, DateTimeOffset now)
    {
        var observed = EvidenceTime(bags?.ObservedAt, now);
        var stale = Old(bags?.ObservedAt, now);
        if (Capacity(bags) is not { } slots) return new("bags-unknown", observed, stale);
        var fresh = !stale && observed is not null;
        return fresh && slots.Free > LowBagSlots ? null : new("bags", observed, stale, Free: slots.Free, Total: slots.Total);
    }

    static (int Free, int Total)? Capacity(DatedStorageCapacity? bags)
    {
        if (bags?.Slots.Complete != true) return null;
        var slots = bags.Slots.Containers.Where(row => row.Id >= 0).ToArray();
        if (slots.Any(row => row.Slots is null || row.FreeSlots is null)) return null;
        var total = slots.Sum(row => row.Slots!.Value);
        var free = slots.Sum(row => row.FreeSlots!.Value);
        return total > 0 && free >= 0 && free <= total ? (free, total) : null;
    }

    static IEnumerable<(CharacterId, AgendaChecklistRow)> Picks(TodayAdvice advice, DateTimeOffset now)
    {
        if (advice.IsDemo) yield break;
        var groups = advice.Activities.Where(EligiblePick).GroupBy(row => row.CharacterId!);
        foreach (var group in groups)
        foreach (var pick in group.Take(TopPicks))
        {
            var oldest = pick.Evidence.Select(row => row.ObservedAt).DefaultIfEmpty().Min();
            var observed = pick.Evidence.Any(row => EvidenceTime(row.ObservedAt, now) is null) ? null : EvidenceTime(oldest, now);
            var stale = pick.HasStaleInputs || Old(oldest, now);
            var kind = pick.Eligibility == Eligibilities.VerifyFirst || observed is null ? "today-verify" : "today";
            yield return (group.Key, new(kind, observed, stale, Plain(pick.Title.Text, 180, "Today pick")));
        }
    }

    static bool EligiblePick(RankedActivity row) => row.CharacterId is not null && row.Eligibility != Eligibilities.Blocked &&
        row.SupersededByKey is null && !row.Evidence.Any(referral => referral.IsFixture);
}
