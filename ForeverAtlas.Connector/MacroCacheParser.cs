using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ForeverAtlas.Settings.MacroLibrary;

namespace ForeverAtlas.Connector;

/// <summary>Parses bounded UTF-8 cache text into inert macro entries, never into executable actions.</summary>
internal static partial class MacroCacheParser
{
    internal static MacroEntry[]? Parse(string text)
    {
        using var lines = new StringReader(text);
        var entries = new List<MacroEntry>();
        var visited = 0;
        while (lines.ReadLine() is { } line)
        {
            if (++visited > MacroLibraryVersion.MaximumLines) return null;
            if (line.AsSpan().Trim(" \t").IsEmpty) continue;
            if (entries.Count == MacroLibraryVersion.MaximumMacros || Header(line) is not { } entry) return null;
            if (ReadBody(lines, ref visited) is not { } body) return null;
            entries.Add(entry with { Body = body });
        }
        return [.. entries];
    }

    static MacroEntry? Header(string line)
    {
        var match = BlockHeader().Match(line);
        return match.Success && int.TryParse(match.Groups[1].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            ? new(id, StripControls(match.Groups[2].ValueSpan), StripControls(match.Groups[3].ValueSpan.Trim(" \t")), string.Empty)
            : null;
    }

    [GeneratedRegex("""\A[ \t]*MACRO[ \t]+([0-9]+)[ \t]+"([^"]+)"[ \t]+(.*)\z""", RegexOptions.NonBacktracking)]
    private static partial Regex BlockHeader();

    static string? ReadBody(StringReader lines, ref int visited)
    {
        var body = new StringBuilder();
        var first = true;
        while (lines.ReadLine() is { } line)
        {
            if (++visited > MacroLibraryVersion.MaximumLines) return null;
            if (line == "END") return body.ToString();
            if (line.StartsWith("MACRO ", StringComparison.Ordinal) || line.StartsWith("MACRO\t", StringComparison.Ordinal)) return null;
            if (!first) body.Append('\n');
            body.Append(StripControls(line));
            first = false;
        }
        return null;
    }

    static string StripControls(ReadOnlySpan<char> text) => new(text.ToArray().Where(character => !char.IsControl(character)).ToArray());
}
