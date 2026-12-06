using System.Globalization;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.Journalator;

public sealed record JournalatorFile(JournalatorFileCharacter[] Characters, int SkippedRows, int UnsupportedSections, bool HasArchive)
{
    internal const string Source = "journalator";
    internal const int MaxInputBytes = 4 * 1024 * 1024;
    internal const int MaxCharacters = 200;
    internal const int MaxRows = 10_000;
    const int MaxLabelLength = 128;
    const long MaxCopper = 10_000_000_000;
    static readonly string[] _sections = ["Invoices", "Failures", "Posting", "Vendoring"];
    internal static readonly LuaParseLimits Limits = new(MaxInputBytes, MaxDepth: 16, MaxEntries: 160_000, MaxEntriesPerTable: MaxRows);

    public static Result<JournalatorFile, ValidationResult> Parse(string content, WorkspaceId workspace, DateTimeOffset now)
    {
        var parsed = LuaDataParser.ParsePackedAssignments(content, Limits);
        if (parsed.Error is { } error)
        {
            return Invalid($"Invalid or oversized Lua data at line {error.Line}, column {error.Column} ({error.Reason}).");
        }

        var values = parsed.Values!;
        var archive = values.TryGetValue("JOURNALATOR_ARCHIVE", out var stored) && stored is not LuaNil;
        var legacy = values.TryGetValue("JOURNALATOR_LOGS", out var value) && value is LuaTable table && Integer(table, "Version") == 1
            ? table : null;
        // Archivist v1 has its own version; the decoded Journalator payload uses a separate revision (15 at the source pin).
        LuaTable[] stores = [];
        var skippedStores = 0;
        try
        {
            if (archive) (stores, skippedStores) = JournalatorArchive.Read(stored!);
        }
        catch (JournalatorArchiveLimitException error)
        {
            return Invalid(error.Message);
        }
        if (!archive && legacy is null)
        {
            return Invalid(value is LuaTable ? "Only uncompressed Journalator log version 1 is supported." : "No uncompressed JOURNALATOR_LOGS table was found.");
        }

        if (!ReadRows(stores, legacy, now, out var input))
            return Invalid($"The file exceeds the limit of {MaxRows:N0} Journalator rows.");

        var characters = input.Rows.GroupBy(row => SourceKey(workspace, row.Name, row.Realm)).Take(MaxCharacters + 1).ToArray();
        if (characters.Length > MaxCharacters) return Invalid($"The file exceeds the limit of {MaxCharacters} Journalator characters.");
        if (characters.Length == 0) return Invalid("No supported Journalator rows were found.");

        return new JournalatorFile([.. characters.Select(character => new JournalatorFileCharacter(
            character.Key, character.First().Name, character.First().Realm,
            [.. character.GroupBy(row => row.IsLegacy).SelectMany(group => IdentifyRows(workspace, character.Key, group)).DistinctBy(row => row.Key)]))],
            input.Skipped, input.Unsupported + skippedStores + (value is not null and not LuaNil && legacy is null ? 1 : 0), archive);
    }

    static bool ReadRows(LuaTable[] stores, LuaTable? legacy, DateTimeOffset now, out ParsedRows result)
    {
        var rows = new List<JournalatorFileRow>();
        var total = 0;
        var skipped = 0;
        var unsupportedSections = new HashSet<string>(StringComparer.Ordinal);
        var invalidSectionKeys = 0;
        result = new([], 0, 0);
        foreach (var root in legacy is null ? stores : stores.Append(legacy))
        {
            var isLegacy = ReferenceEquals(root, legacy);
            foreach (var entry in root.Entries)
            {
                if (entry.Key is not LuaString name) invalidSectionKeys++;
                else if (name.Value != "Version" && !_sections.Contains(name.Value)) unsupportedSections.Add(name.Value);
            }
            foreach (var section in _sections)
            {
                var value = Field(root, section);
                if (value is LuaNil) continue;
                if (value is not LuaTable table)
                {
                    skipped++;
                    continue;
                }

                total += table.Entries.Count;
                if (total > MaxRows) return false;
                var keys = new HashSet<long>();
                foreach (var entry in table.Entries)
                {
                    if (entry.Key is LuaNumber { Integer: long index } && index > 0 && keys.Add(index) &&
                        entry.Value is LuaTable row && ReadRow(section, row, now) is { } parsed)
                    {
                        rows.Add(parsed with { IsLegacy = isLegacy });
                    }
                    else skipped++;
                }
            }
        }
        result = new([.. rows], skipped, unsupportedSections.Count + invalidSectionKeys);
        return true;
    }

    static JournalatorFileRow? ReadRow(string section, LuaTable row, DateTimeOffset now)
    {
        if (Field(row, "source") is not LuaTable source || Text(source, "character") is not { } name || Text(source, "realm") is not { } realm)
        {
            return null;
        }

        var at = LoggedAt(row, now);
        var kind = RowKind(section, row);
        if (at is null || kind is null) return null;

        var activity = Activity(row, kind.Value, at.Value);
        return activity is null ? null : new(name, realm, activity);
    }

    static DateTimeOffset? LoggedAt(LuaTable row, DateTimeOffset now) =>
        Integer(row, "time") is long seconds && seconds > 0 && seconds <= now.ToUnixTimeSeconds() ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;

    static JournalatorLogRow? Activity(LuaTable row, JournalatorRowKind kind, DateTimeOffset at)
    {
        var itemName = Text(row, "itemName");
        var itemId = ItemId(Field(row, "itemLink"));
        var quantity = Integer(row, "count");
        var count = quantity is > 0 and <= int.MaxValue ? (int?)quantity : null;
        if ((itemName is null && itemId is null) || (count is null && Field(row, "count") is not LuaNil)) return null;

        var activity = new JournalatorLogRow(default, kind, at, itemName, itemId, count);
        return kind switch
        {
            JournalatorRowKind.AuctionSale or JournalatorRowKind.AuctionPurchase => Invoice(row, activity),
            JournalatorRowKind.VendorSale or JournalatorRowKind.VendorPurchase when count.HasValue => Vendor(row, activity, count.Value),
            JournalatorRowKind.AuctionExpired or JournalatorRowKind.AuctionCancelled when count.HasValue => activity,
            JournalatorRowKind.AuctionPosted when count.HasValue => activity with
            {
                DepositCopper = Copper(row, "deposit"),
                BidCopper = Copper(row, "bid"),
                BuyoutCopper = Copper(row, "buyout")
            },
            _ => null
        };
    }

    static JournalatorRowKind? RowKind(string section, LuaTable row) => (section, Text(row, section switch { "Invoices" => "invoiceType", "Failures" => "failedType", _ => "vendorType" })) switch
    {
        ("Invoices", "seller") => JournalatorRowKind.AuctionSale,
        ("Invoices", "buyer") => JournalatorRowKind.AuctionPurchase,
        ("Failures", "expired") => JournalatorRowKind.AuctionExpired,
        ("Failures", "cancelled") => JournalatorRowKind.AuctionCancelled,
        ("Posting", _) => JournalatorRowKind.AuctionPosted,
        ("Vendoring", "sell") => JournalatorRowKind.VendorSale,
        ("Vendoring", "purchase" or "buyback") => JournalatorRowKind.VendorPurchase,
        _ => null
    };

    static JournalatorLogRow? Invoice(LuaTable row, JournalatorLogRow activity)
    {
        var value = Copper(row, "value");
        if (value is null or 0) return null;
        if (activity.Kind == JournalatorRowKind.AuctionPurchase) return activity with { GrossCopper = value };

        var sale = activity with { GrossCopper = value, DepositCopper = Copper(row, "deposit"), CutCopper = Copper(row, "consignment") };
        return sale.SignedCopper > 0 ? sale : null;
    }

    static JournalatorLogRow? Vendor(LuaTable row, JournalatorLogRow activity, int count)
    {
        if (Field(row, "currencies") is LuaTable { Entries.Count: > 0 } || Field(row, "items") is LuaTable { Entries.Count: > 0 }) return activity;
        var unitPrice = Field(row, "unitPrice") switch
        {
            LuaNumber { Integer: { } integer } => integer,
            LuaNumber { Fractional: { } fraction } => fraction,
            _ => double.NaN
        };
        if (!double.IsFinite(unitPrice) || unitPrice < 0) return null;
        var total = unitPrice * count;
        var wholeCopper = Math.Round(total);
        return wholeCopper is >= 0 and <= MaxCopper && Math.Abs(wholeCopper - total) <= 0.00001
            ? activity with { GrossCopper = wholeCopper > 0 ? (long?)wholeCopper : null }
            : null;
    }

    static JournalatorLogRow[] IdentifyRows(WorkspaceId workspace, string sourceKey, IEnumerable<JournalatorFileRow> rows) =>
        [.. rows.Select(row => row.Log).GroupBy(row => row).SelectMany(group => group.Select((row, index) => row with
        {
            Key = ObservationIdentifier.For(Source, workspace, sourceKey, row.Kind.ToString(),
                FormattableString.Invariant($"{row.At.ToUnixTimeSeconds()}:{row.ItemId}:{row.Quantity}:{row.GrossCopper}:{row.DepositCopper}:{row.CutCopper}:{row.BidCopper}:{row.BuyoutCopper}:{index}"),
                row.ItemName ?? string.Empty)
        }))];

    static string SourceKey(WorkspaceId workspace, string name, string realm) =>
        ObservationIdentifier.For("journalator-character", workspace, name.ToUpperInvariant(), realm.ToUpperInvariant()).ToString("N");

    static ValidationResult Invalid(string message) => ValidationResult.Error(message, ["Content"]);

    static LuaValue Field(LuaTable table, string field) => table.TryGetField(field, out var value) ? value : LuaNil.Value;

    static long? Integer(LuaTable table, string field) => Field(table, field) is LuaNumber { Integer: { } value } ? value : null;

    static long? Copper(LuaTable table, string field)
    {
        var amount = Integer(table, field);
        return amount is >= 0 and <= MaxCopper ? amount : null;
    }

    static string? Text(LuaTable table, string field) => Field(table, field) is LuaString { Value.Length: <= MaxLabelLength } text &&
        !string.IsNullOrWhiteSpace(text.Value) && !text.Value.Any(char.IsControl) ? text.Value.Trim() : null;

    static int? ItemId(LuaValue link)
    {
        if (link is not LuaString { Value.Length: <= 512 } text) return null;
        var start = text.Value.IndexOf("|Hitem:", StringComparison.Ordinal);
        if (start < 0) return null;
        var tail = text.Value.AsSpan(start + "|Hitem:".Length);
        var end = tail.IndexOfAny(':', '|');
        return end > 0 && int.TryParse(tail[..end], NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : null;
    }

    sealed record ParsedRows(JournalatorFileRow[] Rows, int Skipped, int Unsupported);

    sealed record JournalatorFileRow(string Name, string Realm, JournalatorLogRow Log, bool IsLegacy = false);
}

public sealed record JournalatorFileCharacter(string Key, string Name, string Realm, JournalatorLogRow[] Rows);
