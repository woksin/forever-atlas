using System.Globalization;

namespace ForeverAtlas.Connector;

internal sealed record ConnectorAdapterDrift(string Adapter, ConnectorLayoutDifference[] Differences, DateTimeOffset? LastGoodImport)
{
    internal void Write(string label)
    {
        var bokmal = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName is "nb" or "no";
        Console.Error.WriteLine(bokmal ? $"{label}: {Adapter}: Strukturen i SavedVariables er endret. Ingen rader importert; tidligere data er beholdt."
            : $"{label}: {Adapter}: SavedVariables layout changed. No rows imported; earlier data was kept.");
        foreach (var field in Differences)
            Console.Error.WriteLine($"  {field.Path}: {Type(field.Expected, bokmal)} → {Type(field.Actual, bokmal)}");
        if (LastGoodImport is not { } lastGood)
        {
            Console.Error.WriteLine(bokmal ? "  Ingen tidligere vellykket import er registrert." : "  No previous successful import is known.");
            return;
        }
        var elapsed = DateTimeOffset.UtcNow - lastGood;
        var age = $"{Math.Max(0, elapsed.Days)}d {Math.Max(0, elapsed.Hours)}h {Math.Max(0, elapsed.Minutes)}m";
        Console.Error.WriteLine(bokmal ? $"  Siste vellykkede import: {lastGood:g} ({age} siden)." : $"  Last good import: {lastGood:g} ({age} ago).");
    }

    static string Type(string type, bool bokmal) => (type, bokmal) switch
    {
        ("supportedVersion", false) => "supported version", ("supportedVersion", true) => "støttet versjon",
        ("unsupportedVersion", false) => "unsupported version", ("unsupportedVersion", true) => "versjon uten støtte",
        ("differentShape", false) => "different shape", ("differentShape", true) => "annen struktur",
        ("missing", true) => "mangler", ("table", true) => "tabell", ("string", true) => "tekst",
        ("integer", true) => "heltall", ("number", true) => "tall", ("boolean", true) => "boolsk verdi",
        ("tableRows", true) => "tabellrader", ("integerRows", true) => "rader med heltall", ("numberRows", true) => "rader med tall",
        _ => type
    };
}

internal sealed record ConnectorLayoutDifference(string Path, string Expected, string Actual);
