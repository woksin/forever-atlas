using System.Globalization;
using System.Text.RegularExpressions;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Settings.Addons.ErrorDigest;

namespace ForeverAtlas.Connector;

/// <summary>Parses only BugGrabberDB.errors. Raw records are local to the scan and are never serialized.</summary>
internal static partial class BugGrabberFile
{
    internal const int MaximumFileBytes = 4 * 1024 * 1024;
    // BugGrabber caps its own store at 500 errors. Allow headroom for larger variants within the same byte budget.
    const int MaximumStoreEntries = 1000;
    static readonly LuaParseLimits _limits = new(MaximumFileBytes, MaxDepth: 8, MaxStringBytes: MaximumFileBytes,
        MaxEntries: 16_384, MaxEntriesPerTable: MaximumStoreEntries, MaxNumberCharacters: 32) { MaxNodes = 40_000 };

    internal sealed record Entry(DateTimeOffset Time, int Count, string Message, string? Stack);

    internal static Entry[]? Read(string content)
    {
        if (LuaDataParser.ParseWithInputBoundedStrings(content, _limits).Values?.GetValueOrDefault("BugGrabberDB") is not LuaTable db ||
            !db.TryGetField("errors", out var value) || value is not LuaTable errors) return null;

        var entries = new List<Entry>(errors.Entries.Count);
        var indices = new HashSet<long>();
        foreach (var (key, entry) in errors.Entries)
        {
            if (key is not LuaNumber { Integer: long index } || index <= 0 || !indices.Add(index) ||
                entry is not LuaTable error || Text(error, "message") is not { Length: > 0 } message ||
                !TryReadTime(error, out var time) || !TryReadCounter(error, out var count)) return null;
            // Never copy the locals field, even to a temporary digest record.
            entries.Add(new(time, count, message, Text(error, "stack")));
        }
        return entries.ToArray();
    }

    internal static AddonErrorReport Summarize(IEnumerable<Entry> entries, IReadOnlyDictionary<string, string?> versions, string[] privateNames)
    {
        var masking = new AddonErrorMasking(privateNames);
        var latest = entries.OrderByDescending(entry => entry.Time).Take(AddonErrorReport.MaximumErrors + 1).ToArray();
        var groups = latest.Take(AddonErrorReport.MaximumErrors)
            .GroupBy(entry => Attribute(entry, versions, masking), StringComparer.OrdinalIgnoreCase)
            .Select(group => SummarizeGroup(group, versions, masking))
            .OrderByDescending(group => group.Occurrences).ThenBy(group => group.Addon, StringComparer.OrdinalIgnoreCase).ToArray();
        return new(ErrorCaptureState.Recorded, latest.Length > AddonErrorReport.MaximumErrors, groups);
    }

    static AddonErrorGroup SummarizeGroup(IGrouping<string?, Entry> group, IReadOnlyDictionary<string, string?> versions, AddonErrorMasking masking)
    {
        var sample = group.First(); // newest retained entry
        var version = group.Key is { } addon ? masking.Version(versions.GetValueOrDefault(addon)) : null;
        return new(group.Key, version, group.Last().Time, sample.Time, group.Sum(entry => entry.Count),
            masking.Apply(sample.Message, AddonErrorReport.MaximumMessage),
            sample.Stack is { Length: > 0 } stack ? masking.Apply(stack, AddonErrorReport.MaximumStack) : null);
    }

    static string? Attribute(Entry entry, IReadOnlyDictionary<string, string?> versions, AddonErrorMasking masking)
    {
        var match = AddonFrame().Match(entry.Message);
        if (!match.Success && entry.Stack is { } stack) match = AddonFrame().Match(stack);
        if (!match.Success) return null;
        var addon = match.Groups[1].Value;
        if (!masking.IsAddonFolder(addon)) return null;
        return versions.ContainsKey(addon) || !AddonErrorMasking.CharacterRealm().IsMatch(addon) ? addon : null;
    }

    static string? Text(LuaTable error, string name) => error.TryGetField(name, out var value) && value is LuaString text ? text.Value : null;

    static bool TryReadCounter(LuaTable error, out int count)
    {
        count = 1; // Older BugGrabber stores did not aggregate duplicates.
        if (!error.TryGetField("counter", out var value)) return true;
        if (value is not LuaNumber { Integer: > 0 and <= AddonErrorReport.MaximumCounter } number) return false;
        count = (int)number.Integer.Value;
        return true;
    }

    static bool TryReadTime(LuaTable error, out DateTimeOffset time)
    {
        time = default;
        if (!error.TryGetField("time", out var value)) return false;
        if (value is LuaNumber { Integer: >= 0 and <= 253402300799L } number)
        {
            time = DateTimeOffset.FromUnixTimeSeconds(number.Integer.Value);
            return true;
        }
        return value is LuaString text && DateTimeOffset.TryParseExact(text.Value, "yyyy/MM/dd HH:mm:ss", CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeLocal, out time) && time >= DateTimeOffset.UnixEpoch;
    }

    [GeneratedRegex(@"(?:\A|[^\p{L}\p{N}_])Interface[/\\]AddOns[/\\]([^/\\\r\n]+)[/\\]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex AddonFrame();
}
