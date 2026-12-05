using ForeverAtlas.Accounts.Import.ClientObservations;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Agenda.EventPrep;

public record PrepWindowId(Guid Value) : ConceptAs<Guid>(Value)
{
    public static readonly PrepWindowId NotSet = new(Guid.Empty);
}

/// <summary>Player intent only. The optional calendar sighting is a copied, unverified report, not a schedule.</summary>
public record PrepWindowDetails(
    string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Place, int LeadHours,
    int[] ItemIds, string? PlayerNote = null, CalendarSighting? Calendar = null)
{
    internal const int MaximumItems = 50;
    const int MaximumLeadHours = 720;

    internal bool IsValid() =>
        IsShortLine(Title, 128) && IsShortLine(Place, 240) &&
        (PlayerNote is null || PlayerNote.Length <= 240 && !PlayerNote.Any(char.IsControl)) &&
        StartsAt >= DateTimeOffset.UnixEpoch && EndsAt > StartsAt && LeadHours is >= 0 and <= MaximumLeadHours &&
        ItemIds is { Length: <= MaximumItems } && ItemIds.All(id => id > 0) && ItemIds.Distinct().Count() == ItemIds.Length &&
        (Calendar is null || (Calendar.IsValid() && SameInstant(Calendar.ObservedAt, StartsAt) && SameInstant(Calendar.ReportedEndAt, EndsAt)));

    internal PrepWindowDetails Normalized(CalendarSighting? calendar) => this with
    {
        Title = Title.Trim(),
        StartsAt = (calendar?.ObservedAt ?? StartsAt).ToUniversalTime(),
        EndsAt = (calendar?.ReportedEndAt ?? EndsAt).ToUniversalTime(),
        Place = Place.Trim(),
        PlayerNote = string.IsNullOrWhiteSpace(PlayerNote) ? null : PlayerNote.Trim(),
        Calendar = calendar is null ? null : calendar with
        {
            ObservedAt = calendar.ObservedAt.ToUniversalTime(), ReportedEndAt = calendar.ReportedEndAt.ToUniversalTime()
        },
        ItemIds = [.. ItemIds.Order()]
    };

    internal bool UsesOnlyWantedItems(WantedList? wanted, PrepWindowDetails? previous = null) =>
        ItemIds.All(id => previous?.ItemIds.Contains(id) == true || wanted?.Items.Any(item => item.ItemId == id) == true);

    internal CalendarSighting? MatchCalendar(WorkspaceContents workspace, CalendarSighting? previous = null)
    {
        if (Calendar is not { } selected) return null;
        if (previous is not null && Matches(previous, selected)) return previous;
        return workspace.ClientObservations?.Calendar.FirstOrDefault(sighting => Matches(sighting, selected));
    }

    static bool IsShortLine(string? value, int maximum) =>
        value is not null && value.Length <= maximum && !string.IsNullOrWhiteSpace(value) && !value.Any(char.IsControl);

    static bool Matches(CalendarSighting known, CalendarSighting selected) =>
        known.Kind == selected.Kind && known.Title == selected.Title &&
        SameInstant(known.ObservedAt, selected.ObservedAt) && SameInstant(known.ReportedEndAt, selected.ReportedEndAt);

    // The browser can only round-trip milliseconds. Keep the original observation precision in the event.
    static bool SameInstant(DateTimeOffset first, DateTimeOffset second) => first.ToUnixTimeMilliseconds() == second.ToUnixTimeMilliseconds();
}
