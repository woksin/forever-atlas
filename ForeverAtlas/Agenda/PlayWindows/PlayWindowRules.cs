namespace ForeverAtlas.Agenda.PlayWindows;

/// <summary>
/// A time the player says they can usually play on one weekday (ADR 0262): a wall-clock start in the player's own
/// local time and a length. It is the player's statement about themselves, never an instant and never a game fact.
/// </summary>
/// <param name="Weekday">The weekday, with Sunday as 0, as quiet hours count days.</param>
/// <param name="StartMinute">The wall-clock minute of the day the window starts on.</param>
/// <param name="Minutes">How long the window is. It ends on the same day.</param>
public record PlayWindow(int Weekday, int StartMinute, int Minutes);

/// <summary>What a set of play windows may hold.</summary>
public static class PlayWindowRules
{
    public const int MinimumMinutes = 15;
    public const int MinutesPerDay = 1440;
    public const int MaximumPerWeekday = 4;
    public const int MaximumWindows = 7 * MaximumPerWeekday;

    /// <summary>The first reason the windows cannot be kept as stated, or null when they are well formed.</summary>
    /// <param name="windows">The windows to check.</param>
    /// <returns>The reason, or null.</returns>
    public static string? Problem(IReadOnlyCollection<PlayWindow?>? windows)
    {
        if (windows is null) return "State the play windows; an empty list clears them.";
        if (windows.Count > MaximumWindows) return $"Keep at most {MaximumWindows} play windows.";
        if (windows.Any(window => window is null || !IsWellFormed(window)))
            return $"Each play window needs a weekday, a start within the day and at least {MinimumMinutes} minutes that end on the same day.";

        var days = windows.GroupBy(window => window!.Weekday).ToArray();
        if (days.Any(day => day.Count() > MaximumPerWeekday)) return $"Keep at most {MaximumPerWeekday} play windows on one weekday.";

        return days.Any(day => Overlaps([.. day.OrderBy(window => window!.StartMinute)]))
            ? "Play windows on the same weekday must not overlap."
            : null;
    }

    /// <summary>The windows in the one order they are stored and compared in.</summary>
    /// <param name="windows">The windows to order.</param>
    /// <returns>The windows by weekday and start.</returns>
    public static PlayWindow[] Ordered(IEnumerable<PlayWindow> windows) =>
        [.. windows.OrderBy(window => window.Weekday).ThenBy(window => window.StartMinute)];

    static bool IsWellFormed(PlayWindow window) =>
        window.Weekday is >= 0 and <= 6 && window.StartMinute is >= 0 and < MinutesPerDay &&
        window.Minutes >= MinimumMinutes && window.Minutes <= MinutesPerDay - window.StartMinute;

    static bool Overlaps(PlayWindow?[] ordered) =>
        ordered.Zip(ordered.Skip(1)).Any(pair => pair.First!.StartMinute + pair.First.Minutes > pair.Second!.StartMinute);
}
