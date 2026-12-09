using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import.ClientObservations;

/// <summary>A positive, unverified sighting. The reported end is not a schedule or forecast.</summary>
public record CalendarSighting(string Kind, string Title, DateTimeOffset ObservedAt, DateTimeOffset ReportedEndAt)
{
    internal (DateOnly Day, string Kind, string Title, DateTimeOffset End) Key =>
        (DateOnly.FromDateTime(ObservedAt.UtcDateTime), Kind, Title, ReportedEndAt);

    internal bool IsValid() => Kind is "holiday" or "world" && Title is { Length: <= 128 } &&
        !string.IsNullOrWhiteSpace(Title) && !Title.Any(character => char.IsControl(character) || character == '|') &&
        ObservedAt > DateTimeOffset.UnixEpoch && ReportedEndAt > ObservedAt;
}

public record ExportedEventCalendar(int Version, CalendarSighting[] Rows)
{
    public const int CurrentVersion = 1;
    public const int MaximumRows = 256;

    internal bool IsValid() => Version == CurrentVersion && Rows is { Length: <= MaximumRows } &&
        Rows.All(row => row is not null && row.IsValid()) && Rows.Select(row => row.Key).Distinct().Count() == Rows.Length;
}

/// <summary>A sampled API group and state; no character identifiers, payloads, counts or API errors.</summary>
public record ApiCapabilityInterval(string Group, string State, DateTimeOffset FirstSeenAt, DateTimeOffset LastSeenAt)
{
    internal (string Group, string State) Key => (Group, State);

    internal bool IsValid() => ExportedApiCapabilities.Groups.Contains(Group) && State is "answered" or "absent" or "empty" &&
        FirstSeenAt > DateTimeOffset.UnixEpoch && LastSeenAt >= FirstSeenAt;

    internal bool Extends(ApiCapabilityInterval held) => FirstSeenAt < held.FirstSeenAt || LastSeenAt > held.LastSeenAt;

    internal ApiCapabilityInterval With(ApiCapabilityInterval other) => this with
    {
        FirstSeenAt = FirstSeenAt < other.FirstSeenAt ? FirstSeenAt : other.FirstSeenAt,
        LastSeenAt = LastSeenAt > other.LastSeenAt ? LastSeenAt : other.LastSeenAt
    };
}

public record ExportedApiCapabilities(int Version, ApiCapabilityInterval[] Rows)
{
    public const int CurrentVersion = 1;

    internal static readonly HashSet<string> Groups = new(StringComparer.Ordinal)
    {
        "achievements", "calendar", "guildBank", "honor", "identity", "playerGUID", "region", "stats", "clientBuild", "containers", "bank",
        "equipment", "items", "lootLog", "money", "currencies", "mail", "auctionInvoices", "outgoingMail", "auctions", "professions", "recipes",
        "recipeCooldowns", "reputation", "lockouts", "instanceEntries", "worldBuffs", "playedTime", "requestTimePlayed", "quests", "questHistory",
        "mounts", "talents", "foreverLegacyChallenges", "foreverLegacyPoints", "foreverWellRested", "foreverLibraryBooks"
    };

    public static int MaximumRows => Groups.Count * 3;

    internal bool IsValid() => Version == CurrentVersion && Rows is not null && Rows.Length <= MaximumRows &&
        Rows.All(row => row is not null && row.IsValid()) && Rows.Select(row => row.Key).Distinct().Count() == Rows.Length;
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("event-calendar-observed")]
public record EventCalendarObserved(CalendarSighting[] Rows);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("api-capabilities-observed")]
public record ApiCapabilitiesObserved(ApiCapabilityInterval[] Rows);

/// <summary>Retained workspace observations, also read as part of the guarded import decision.</summary>
public record WorkspaceClientObservations(CalendarSighting[] Calendar, ApiCapabilityInterval[] Capabilities)
{
    internal static readonly WorkspaceClientObservations Empty = new([], []);

    internal EventCalendarObserved? NewCalendar(ExportedEventCalendar? incoming, bool merging)
    {
        if (incoming?.Rows is not { Length: > 0 } rows) return null;
        var keys = Calendar.Select(row => row.Key).ToHashSet();
        var added = rows.Where(row => !keys.Contains(row.Key));
        // Merging never crowds out a sighting the destination already holds.
        var retained = Recent(merging ? added.Take(ExportedEventCalendar.MaximumRows - Calendar.Length) : Calendar.Concat(added));
        var changed = retained.Where(row => !keys.Contains(row.Key)).ToArray();
        return changed.Length == 0 ? null : new(changed);
    }

    internal ApiCapabilitiesObserved? NewCapabilities(ExportedApiCapabilities? incoming)
    {
        if (incoming?.Rows is not { Length: > 0 } rows) return null;
        var held = Capabilities.ToDictionary(row => row.Key);
        var changed = rows.Where(row => !held.TryGetValue(row.Key, out var old) || row.Extends(old)).ToArray();
        return changed.Length == 0 ? null : new(changed);
    }

    internal WorkspaceClientObservations Apply(EventCalendarObserved observed) => this with
    {
        Calendar = Recent(Calendar.Concat(observed.Rows).DistinctBy(row => row.Key))
    };

    internal WorkspaceClientObservations Apply(ApiCapabilitiesObserved observed) => this with
    {
        Capabilities = [.. Capabilities.Concat(observed.Rows).GroupBy(row => row.Key)
            .Select(rows => rows.Aggregate((first, next) => first.With(next)))
            .OrderBy(row => row.Group, StringComparer.Ordinal).ThenBy(row => row.State, StringComparer.Ordinal)]
    };

    static CalendarSighting[] Recent(IEnumerable<CalendarSighting> rows) =>
        [.. rows.OrderByDescending(row => row.Key.Day).ThenBy(row => row.Kind, StringComparer.Ordinal)
            .ThenBy(row => row.Title, StringComparer.Ordinal).ThenBy(row => row.ReportedEndAt).Take(ExportedEventCalendar.MaximumRows)];
}
