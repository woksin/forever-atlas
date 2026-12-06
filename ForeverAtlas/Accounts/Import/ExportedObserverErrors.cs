namespace ForeverAtlas.Accounts.Import;

/// <summary>A bounded snapshot of the addon's own guarded failures, not proof that a section is missing.</summary>
public record ExportedObserverErrors(int Version, DateTimeOffset ObservedAt, ObserverFailure[] Rows)
{
    public const int MaximumRows = 32;

    internal bool IsValid() => Version == 1 && Rows is { Length: > 0 and <= MaximumRows } &&
        Rows.All(row => row is not null && row.IsValid(ObservedAt)) &&
        Rows.Select(row => row.Observer).Distinct(StringComparer.Ordinal).Count() == Rows.Length;
}

/// <summary>Only Atlas-owned identifiers, fixed message text, times, counts and numeric versions cross the import boundary.</summary>
public record ObserverFailure(string Observer, string Message, int Count, DateTimeOffset FirstAt, DateTimeOffset LastAt,
    string? AddonVersion, string? ClientBuild)
{
    static readonly HashSet<string> _observers = new(StringComparer.Ordinal)
    {
        "apiCapabilities", "auctionMail", "auctions", "bags", "bank", "clientBuild", "coinMovement", "currencies",
        "deaths", "equipment", "eventCalendar", "flightMaps", "hearth", "identity", "instanceEntries", "items",
        "legacyChallenges", "legacyPoints", "libraryBooks", "lockouts", "lootLog", "mail", "money", "mounts",
        "outgoingMail", "playedTime", "playSessions", "professions", "pvpProgress", "quests", "realmClock", "repairQuote", "reputation",
        "specSnapshot", "stats", "talents", "worldBuffs", "xpGains", "companions", "titles", "toys"
    };

    static readonly HashSet<string> _probes = new(StringComparer.Ordinal)
    {
        "auctionInvoices", "auctions", "bank", "clientBuild", "containers", "currencies", "deaths", "equipment",
        "flightMaps", "foreverLegacyChallenges", "foreverLegacyPoints", "foreverLibraryBooks", "foreverWellRested",
        "hearth", "identity", "instanceEntries", "items", "lockouts", "lootLog", "mail", "money", "mounts", "outgoingMail",
        "playedTime", "playerGUID", "professions", "pvpProgress", "questHistory", "quests", "recipeCooldowns", "recipes",
        "realmClock", "region", "repairQuote", "reputation", "requestTimePlayed", "specSnapshot", "stats", "talents", "worldBuffs", "xpGains", "companions", "titles", "toys"
    };

    internal bool IsValid(DateTimeOffset observedAt) => Observer is { Length: > 0 and <= 48 } &&
        (_observers.Contains(Observer) || (Observer.StartsWith("probe:", StringComparison.Ordinal) && _probes.Contains(Observer[6..]))) &&
        Message is ("Observer raised a Lua error" or "Restricted client value") && Count is > 0 and <= 1_000_000 &&
        FirstAt >= DateTimeOffset.UnixEpoch && FirstAt <= LastAt && LastAt <= observedAt &&
        (AddonVersion is null || AddonVersion is { Length: > 0 and <= 24 } &&
            char.IsAsciiDigit(AddonVersion[0]) && char.IsAsciiDigit(AddonVersion[^1]) &&
            AddonVersion.All(value => char.IsAsciiDigit(value) || value == '.')) &&
        (ClientBuild is null || ClientBuild is { Length: > 0 and <= 24 } && ClientBuild.All(char.IsAsciiDigit));
}
