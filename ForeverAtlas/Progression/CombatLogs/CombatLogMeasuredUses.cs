using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.CombatLogs.Listing;

namespace ForeverAtlas.Progression.CombatLogs;

/// <summary>A positive count in one observed raid segment, not a rate or proof of zero use elsewhere.</summary>
public record CombatLogMeasuredUse(int Count, DateTimeOffset MeasuredAt, string Instance);

internal static class CombatLogMeasuredUses
{
    internal static Dictionary<(CharacterId Character, int ItemId), CombatLogMeasuredUse> Latest(IEnumerable<CombatLogFile> files) => files
        .Where(file => !file.Capture.Partial)
        .SelectMany(file => file.Capture.Raids)
        .SelectMany(raid => raid.Uses.GroupBy(use => (use.CharacterId, use.ItemId))
            .Select(group => (group.Key, Sample: new CombatLogMeasuredUse(group.Count(), group.Max(use => use.At), raid.Instance))))
        .GroupBy(row => row.Key)
        // Do not combine counts from different segments/files: separate exports of one client log can overlap.
        .ToDictionary(group => group.Key, group => group.Select(row => row.Sample).OrderByDescending(sample => sample.MeasuredAt)
            .ThenBy(sample => sample.Count).ThenBy(sample => sample.Instance, StringComparer.Ordinal).First());
}
