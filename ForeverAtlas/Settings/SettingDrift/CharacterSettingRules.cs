using System.Globalization;
using System.Text.RegularExpressions;

namespace ForeverAtlas.Settings.SettingDrift;

/// <summary>The entire allow-list for character cache data, shared by the reader and the report validator.</summary>
internal static partial class CharacterSettingRules
{
    internal static bool IsBinding(ReadOnlySpan<char> key, ReadOnlySpan<char> action) =>
        key.Length is > 0 and <= 32 && action.Length is > 0 and <= 64 && BindingKey().IsMatch(key) && BindingAction().IsMatch(action);

    static readonly string[] Toggles = ["0", "1"];
    static readonly string[] ChatStyles = ["classic", "im"];
    static readonly string[] Timestamps = ["none", "%H:%M", "%H:%M:%S", "%I:%M", "%I:%M:%S", "%I:%M %p", "%I:%M:%S %p"];

    internal static string? NormalizeSetting(ReadOnlySpan<char> name, ReadOnlySpan<char> value) => name switch
    {
        "cameraDistanceMaxZoomFactor" => NormalizeNumber(value, 4),
        "cameraYawMoveSpeed" or "cameraPitchMoveSpeed" => NormalizeNumber(value, 360),
        "uiScale" => NormalizeNumber(value, 2),
        _ => NormalizeChoice(name, value)
    };

    static string? NormalizeChoice(ReadOnlySpan<char> name, ReadOnlySpan<char> value) => name switch
    {
        "useUiScale" or "nameplateShowFriends" or "nameplateShowEnemies" or "nameplateMotion" => Match(value, Toggles),
        "chatStyle" => Match(value, ChatStyles),
        "showTimestamps" => Match(value.TrimEnd(' '), Timestamps),
        _ => null
    };

    static string? Match(ReadOnlySpan<char> value, string[] options)
    {
        foreach (var option in options)
            if (value.SequenceEqual(option)) return option;
        return null;
    }

    static string? NormalizeNumber(ReadOnlySpan<char> value, decimal maximum) =>
        value.Length is > 0 and <= 12 && char.IsAsciiDigit(value[0]) && value.IndexOfAnyExcept("0123456789.") < 0 &&
        decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) && number <= maximum
            ? number.ToString("0.###########", CultureInfo.InvariantCulture)
            : null;

    [GeneratedRegex(@"\A(?:(?:ALT|CTRL|SHIFT|META)-){0,4}(?:[A-Z0-9`~!@#$%^&*()_=+\[\]{}\\|;:'"",.<>/?-]|" +
        @"F(?:[1-9]|1[0-9]|2[0-4])|BUTTON(?:[1-9]|[12][0-9]|3[01])|NUMPAD(?:[0-9]|PLUS|MINUS|MULTIPLY|DIVIDE|DECIMAL|ENTER)|" +
        @"BACKSPACE|CAPSLOCK|DELETE|DOWN|END|ENTER|ESCAPE|HOME|INSERT|LEFT|MOUSEWHEELDOWN|MOUSEWHEELUP|NUMLOCK|" +
        @"PAGEDOWN|PAGEUP|PAUSE|PRINTSCREEN|RIGHT|SCROLLLOCK|SPACE|TAB|UP)\z", RegexOptions.CultureInvariant)]
    private static partial Regex BindingKey();

    [GeneratedRegex(@"\A[A-Z][A-Z0-9_]{0,63}\z", RegexOptions.CultureInvariant)]
    private static partial Regex BindingAction();
}
