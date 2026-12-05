using ForeverAtlas.Agenda.SoftReserves;
using ForeverAtlas.Agenda.SoftReserves.Listing;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

public record SoftReserveExport(SoftReserveDetails Details, DateTimeOffset NotedAt)
{
    internal static SoftReserveExport[]? From(SoftReserveBook? book) => book?.Entries is { Length: > 0 } entries
        ? [.. entries.OrderBy(entry => entry.Details.Key.OwnerId.Value).ThenBy(entry => entry.Details.Key.WeekOf)
            .ThenBy(entry => entry.Details.Key.Raid, StringComparer.Ordinal).ThenBy(entry => entry.Details.Key.ItemId)
            .ThenBy(entry => entry.Details.Key.ItemName, StringComparer.Ordinal).Select(entry => new SoftReserveExport(entry.Details, entry.NotedAt))]
        : null;

    internal static bool Valid(SoftReserveExport[] entries)
    {
        var seen = new HashSet<SoftReserveKey>();
        return entries.Length <= SoftReserveBook.MaximumEntries && entries.All(entry => entry is { Details: { } details } &&
            details.IsValid() && entry.NotedAt > DateTimeOffset.UnixEpoch && seen.Add(details.Key.Identity()));
    }
}
