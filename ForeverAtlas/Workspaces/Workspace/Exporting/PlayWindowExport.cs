using ForeverAtlas.Agenda.PlayWindows;
using ForeverAtlas.Agenda.PlayWindows.Setting;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>One of the player's stated weekly play windows in a workspace backup (ADR 0262).</summary>
public record PlayWindowExport(int Weekday, int StartMinute, int Minutes)
{
    internal static PlayWindowExport[]? From(PlayWindowAvailability? availability) =>
        availability is { Windows.Length: > 0 }
            ? [.. PlayWindowRules.Ordered(availability.Windows).Select(window => new PlayWindowExport(window.Weekday, window.StartMinute, window.Minutes))]
            : null;

    internal static PlayWindowExport[] Ordered(PlayWindowExport[] windows) =>
        [.. windows.Where(window => window is not null).OrderBy(window => window.Weekday).ThenBy(window => window.StartMinute)];

    internal static PlayWindow[] ToWindows(PlayWindowExport?[] windows) =>
        [.. windows.Where(window => window is not null).Select(window => new PlayWindow(window!.Weekday, window.StartMinute, window.Minutes))];
}
