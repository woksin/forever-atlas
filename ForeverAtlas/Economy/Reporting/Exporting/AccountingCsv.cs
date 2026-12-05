using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ForeverAtlas.Economy.Reporting.Exporting;

internal sealed partial class AccountingCsv
{
    static readonly CultureInfo _invariant = CultureInfo.InvariantCulture;
    static readonly char[] _quotedCharacters = [',', '"', '\r', '\n'];
    readonly StringBuilder _csv = new();

    internal AccountingCsv(params string[] headings) => Append(headings.Select(Escape));

    internal void Row(params object?[] cells) => Append(cells.Select(Format));

    internal byte[] Bytes() => Encoding.UTF8.GetBytes(_csv.ToString());

    internal static long? AgeSeconds(DateTimeOffset? at, DateTimeOffset now) =>
        at is { } observed && observed != default && observed <= now ? (now - observed).Ticks / TimeSpan.TicksPerSecond : null;

    internal static decimal? Gold(long? copper) => copper / 10_000m;

    void Append(IEnumerable<string> cells) => _csv.AppendJoin(',', cells).Append("\r\n");

    static string Format(object? cell) => cell switch
    {
        null => "",
        bool flag => flag ? "true" : "false",
        DateTimeOffset at => at.UtcDateTime.ToString("O", _invariant),
        decimal gold => gold.ToString("0.0000", _invariant),
        int or long or Guid => ((IFormattable)cell).ToString(null, _invariant),
        _ => Escape(cell.ToString() ?? "")
    };

    static string Escape(string value)
    {
        // Protect text before RFC 4180 escaping; typed negative amounts remain numeric.
        if (FormulaPrefix().IsMatch(value)) value = "'" + value;
        return value.IndexOfAny(_quotedCharacters) >= 0 ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }

    [GeneratedRegex(@"^\s*[=+\-@＝＋－＠\t\r\n]", RegexOptions.CultureInvariant)]
    private static partial Regex FormulaPrefix();
}
