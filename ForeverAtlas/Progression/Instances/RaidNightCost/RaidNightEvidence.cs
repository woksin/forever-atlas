using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.Attendance;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Progression.CombatLogs;
using ForeverAtlas.Progression.CombatLogs.Listing;
using ForeverAtlas.Progression.Instances.Recaps;

namespace ForeverAtlas.Progression.Instances.RaidNightCost;

internal sealed record RaidNightEvidence(CharacterDetail Owner, DateOnly Date, RaidAttendanceCapture[] Entries,
    InstanceRecap[] Recaps, CombatLogUse[] Uses, LedgerEntry[] Cash, ExportedRepairQuote? RepairQuote);

internal sealed record RaidNightInputs(IEnumerable<CharacterDetail> Owners, IEnumerable<RaidAttendanceEvidence> Attendance,
    IEnumerable<CombatLogFile> Logs, IEnumerable<LedgerEntry> Ledger)
{
    const int MaximumNights = 20;

    internal RaidNightEvidence[] Recent(TimeZoneInfo zone, DateTimeOffset now, IReadOnlySet<Guid> linkedTargets)
    {
        var owners = Owners.ToDictionary(character => character.Id);
        var nights = EntriesByNight(zone, now, owners);
        if (nights.Length == 0) return [];

        var uses = UsesByNight(zone, now);
        var cash = ExpensesByNight(zone, now);
        return [.. nights.Select(night =>
        {
            var owner = owners[night.Key.CharacterId];
            var entries = night.Select(row => row.Capture).OrderBy(entry => entry.At).ToArray();
            var raidNames = entries.Select(entry => entry.Raid?.Name).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
            var measured = uses[night.Key].Where(row => raidNames.Contains(row.Instance)).Select(row => row.Use).Distinct();
            var payments = cash[night.Key].Where(row => row.Category == LedgerCategory.Repairs ||
                (row.Description is { } raid && raidNames.Contains(raid.Trim())));
            // The latest quote can be overwritten by a routed alias without bringing an entry identifier along.
            var quote = linkedTargets.Contains(owner.Id.Value) ? null : QuoteThatNight(owner.RepairQuote, entries[0].At, now, zone);
            return new RaidNightEvidence(owner, night.Key.Date, entries, RecapsFor(owner, entries, now), [.. measured], [.. payments], quote);
        })];
    }

    IGrouping<Night, RaidEntry>[] EntriesByNight(TimeZoneInfo zone, DateTimeOffset now, IReadOnlyDictionary<CharacterId, CharacterDetail> owners) =>
        Attendance.Where(row => owners.ContainsKey(row.Id))
            .SelectMany(row => row.Captures.Where(capture => capture is { EntryRecordId: not null, Raid: not null } && capture.At <= now)
                .Select(capture => new RaidEntry(row.Id, capture)))
            .GroupBy(entry => new Night(entry.CharacterId, LocalDate(entry.Capture.At, zone)))
            .OrderByDescending(night => night.Key.Date).ThenByDescending(night => night.Max(entry => entry.Capture.At))
            .ThenBy(night => night.Key.CharacterId.Value).Take(MaximumNights).ToArray();

    // Use the segment's start date, not each use's date, so a raid ending after midnight stays with its entry date.
    ILookup<Night, (CombatLogUse Use, string Instance)> UsesByNight(TimeZoneInfo zone, DateTimeOffset now) =>
        Logs.Where(file => !file.Capture.Partial).SelectMany(file => file.Capture.Raids)
            .SelectMany(raid => raid.Uses.Where(use => use.At <= now)
                .Select(use => (Night: new Night(use.CharacterId, LocalDate(raid.EnteredAt, zone)), Use: use, raid.Instance)))
            .ToLookup(row => row.Night, row => (row.Use, row.Instance));

    ILookup<Night, LedgerEntry> ExpensesByNight(TimeZoneInfo zone, DateTimeOffset now) =>
        Ledger.Where(row => row.CharacterId is not null && (row.Category == LedgerCategory.Gdkp || row.HappenedAt <= now))
            .ToLookup(row => new Night(row.CharacterId!, row.Category == LedgerCategory.Gdkp
                ? DateOnly.FromDateTime(row.HappenedAt.UtcDateTime) : LocalDate(row.HappenedAt, zone)));

    static InstanceRecap[] RecapsFor(CharacterDetail owner, RaidAttendanceCapture[] entries, DateTimeOffset now)
    {
        // The addon gives the entry and its recap the same record id. A dungeon recap on the same date is not raid loot.
        var keys = entries.Select(entry => (entry.EntryRecordId, entry.At)).ToHashSet();
        return [.. (owner.InstanceRecaps?.Rows ?? []).Where(recap => keys.Contains((recap.Id, recap.EnteredAt)) && recap.ExitedAt <= now)];
    }

    static ExportedRepairQuote? QuoteThatNight(ExportedRepairQuote? quote, DateTimeOffset firstEntry, DateTimeOffset now, TimeZoneInfo zone) =>
        quote is { } latest && latest.ObservedAt >= firstEntry && latest.ObservedAt <= now &&
        LocalDate(latest.ObservedAt, zone) == LocalDate(firstEntry, zone) ? latest : null;

    static DateOnly LocalDate(DateTimeOffset instant, TimeZoneInfo zone) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);

    readonly record struct Night(CharacterId CharacterId, DateOnly Date);

    readonly record struct RaidEntry(CharacterId CharacterId, RaidAttendanceCapture Capture);
}
