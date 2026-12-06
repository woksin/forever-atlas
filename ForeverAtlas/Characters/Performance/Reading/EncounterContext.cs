using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.CombatLogs;
using ForeverAtlas.Progression.CombatLogs.Listing;

namespace ForeverAtlas.Characters.Performance.Reading;

internal sealed class EncounterContext(CharacterDetail owner, ExportedSpecSnapshot? spec, IEnumerable<CombatLogFile> logs, TimeZoneInfo zone)
{
    readonly CombatLogRaid[] _raids = [.. logs.Where(log => !log.Capture.Partial).SelectMany(log => log.Capture.Raids)
        .Where(raid => raid.LeftAt.HasValue && raid.CharacterIds.Contains(owner.Id))];

    internal PerformancePoint For(PerformanceRow row)
    {
        var beganAt = row.EndedAt.AddSeconds(-(double)row.DurationSeconds);
        // Use only a single bounded raid segment covering the whole fight. Do not add overlapping logs.
        var raids = _raids.Where(raid => raid.EnteredAt <= beganAt && raid.LeftAt >= row.EndedAt).Take(2).ToArray();
        var raid = raids.Length == 1 ? raids[0] : null;
        var night = DateOf(raid?.EnteredAt ?? beganAt);
        var equipment = owner.Equipment is { Completeness: SectionCompleteness.Complete or SectionCompleteness.Partial, ObservedAt: { } gearAt } gear &&
            IsContemporaneous(gearAt, beganAt, night) ? ItemLevels(gear, gearAt) : null;
        var talents = spec is not null && IsContemporaneous(spec.ObservedAt, beganAt, night)
            ? new PerformanceSpec(spec.ObservedAt, spec.Name, spec.PointsByTree) : null;
        PerformanceUse[] uses = raid is null ? [] : [.. raid.Uses.Where(use => use.CharacterId == owner.Id)
            .GroupBy(use => use.ItemId).OrderBy(group => group.Key).Select(group => new PerformanceUse(group.Key, group.Count()))];

        return new(row, Rate(row.DamageDone, row.DurationSeconds), Rate(row.HealingDone, row.DurationSeconds), equipment, talents, uses);
    }

    static PerformanceEquipment? ItemLevels(EquipmentSection equipment, DateTimeOffset observedAt)
    {
        var levels = equipment.Slots.Select(item => item.ItemLevel).OfType<int>().Where(level => level > 0).ToArray();
        return levels.Length == 0 ? null : new(observedAt, levels.Average(), levels.Length);
    }

    bool IsContemporaneous(DateTimeOffset at, DateTimeOffset beganAt, DateOnly night) => at <= beganAt && DateOf(at) == night;

    DateOnly DateOf(DateTimeOffset at) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime);

    static decimal? Rate(decimal? total, decimal duration) => duration > 0 ? total / duration : null;
}
