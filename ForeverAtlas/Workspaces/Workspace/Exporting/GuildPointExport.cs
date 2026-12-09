using ForeverAtlas.Agenda.GuildPoints;
using ForeverAtlas.Agenda.GuildPoints.Listing;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

public record GuildPointExport(GuildPointBalance Balance, DateTimeOffset TypedAt)
{
    internal static GuildPointExport[]? From(GuildPointsBook? book) => book?.Entries is { Length: > 0 } entries
        ? [.. entries.Select(entry => new GuildPointExport(Balance: entry.Balance, TypedAt: entry.TypedAt))]
        : null;

    internal static bool Valid(GuildPointExport[] entries) => entries.Length <= GuildPointsBook.MaximumEntries &&
        entries.All(entry => entry is { Balance: { } balance } && balance.IsValid() && entry.TypedAt > DateTimeOffset.UnixEpoch) &&
        entries.Select(entry => entry.Entry().Identity()).Distinct().Count() == entries.Length;

    internal GuildPointEntry Entry() => new(Balance: Balance, TypedAt: TypedAt);
}
