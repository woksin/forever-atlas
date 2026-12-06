using System.Text;
using ForeverAtlas.Agenda.PlaySessions.Observing;

namespace ForeverAtlas.Accounts.Import;

/// <summary>Shared validation for the optional Lua observation and its canonical JSON counterpart.</summary>
internal abstract class PlaySessionFields
{
    protected abstract long? Integer(string field);
    protected abstract string? Text(string field);
    protected abstract DateTimeOffset? Timestamp(string field);
    protected abstract IEnumerable<PlaySessionFields>? Rows(string field, int maximum);

    internal ExportedPlaySessions? Section(bool partial)
    {
        if (!partial || Integer("version") != ExportedPlaySessions.CurrentVersion || Timestamp("observedAt") is not { } at || at <= DateTimeOffset.UnixEpoch)
            return null;

        var receipts = Rows("receipts", ExportedPlaySessions.MaximumReceipts)?.Select(row => row.Receipt(at)).OfType<PlaySessionReceipt>() ?? [];
        var retained = ExportedPlaySessions.Retain(receipts);
        return retained.Length == 0 ? null : new(ExportedPlaySessions.CurrentVersion, SectionCompleteness.Partial, at, retained);
    }

    PlaySessionReceipt? Receipt(DateTimeOffset sectionAt)
    {
        if (Plain(Text("receiptId"), 128) is not { } id ||
            Timestamp("startedAt") is not { } started || started <= DateTimeOffset.UnixEpoch ||
            Timestamp("endedAt") is not { } ended || ended < started || ended > sectionAt)
            return null;

        const long MaxCopper = 9_007_199_254_740_991;
        const long MaxCounter = uint.MaxValue;
        var factions = Rows("reputation", ExportedPlaySessions.MaximumFactions)?.ToArray();
        var changes = factions?.Select(row => row.Faction()).OfType<SessionReputationChange>().DistinctBy(row => row.FactionId).ToArray();
        // An empty observed table differs from an array that only had invalid entries.
        if (factions is { Length: > 0 } && changes is { Length: 0 }) changes = null;
        return new(id, started, ended, Number("coinCopper", -MaxCopper, MaxCopper), Number("xpDelta", -MaxCounter, MaxCounter),
            Small("levelDelta", -999, 999), Small("bagItemDelta", -int.MaxValue), Small("durabilityDelta", -int.MaxValue),
            Small("deaths", 0), Played(started, ended), changes);
    }

    protected abstract SessionPlayedTime? Played(DateTimeOffset started, DateTimeOffset ended);

    protected SessionPlayedTime? PlayedBetween(string from, string to, string seconds, DateTimeOffset started, DateTimeOffset ended) =>
        Timestamp(from) is { } first && Timestamp(to) is { } last && first >= started && last > first && last <= ended &&
        Number(seconds, 0, uint.MaxValue) is { } amount ? new(first, last, amount) : null;

    SessionReputationChange? Faction()
    {
        var points = Number("points", -(long)uint.MaxValue, uint.MaxValue);
        var standing = Small("standing", -7, 7);
        return Small("factionId", 1) is { } id && ((points ?? 0) != 0 || (standing ?? 0) != 0)
            ? new(id, Plain(Text("name"), 128), points, standing) : null;
    }

    long? Number(string field, long minimum, long maximum) => Integer(field) is { } value && value >= minimum && value <= maximum ? value : null;

    int? Small(string field, int minimum, int maximum = int.MaxValue) => (int?)Number(field, minimum, maximum);

    static string? Plain(string? value, int maximumBytes) =>
        !string.IsNullOrWhiteSpace(value) && Encoding.UTF8.GetByteCount(value) <= maximumBytes && value.All(ch => !char.IsControl(ch) && ch != '|') ? value : null;
}
