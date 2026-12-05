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
    internal const string Revision = "5ae5814283c2fab31a2ffaa91a22f7d97508f313";
    internal const string Schema = "JOURNALATOR_LOGS.Version = 1; source.{character,realm,faction}; Invoices[].{invoiceType,itemName,playerName,value,count,deposit,consignment,time,source,itemLink}; Failures[].{failedType,itemName,count,time,source,itemLink}; Posting[].{itemName,buyout,bid,count,deposit,time,itemLink,source}. Counterparty and faction not imported. Archives not supported.";
    internal const int MaxInputBytes = 4 * 1024 * 1024;
    internal const int MaxCharacters = 200;
    internal const int MaxRows = 10_000;
    const int MaxLabelLength = 128;
    const long MaxCopper = 10_000_000_000;
    static readonly string[] _sections = ["Invoices", "Failures", "Posting"];
    internal static readonly LuaParseLimits Limits = new(MaxInputBytes, MaxDepth: 16, MaxEntries: 160_000, MaxEntriesPerTable: MaxRows);

    public static Result<JournalatorFile, ValidationResult> Parse(string content, WorkspaceId workspace, DateTimeOffset now)
    {
        var parsed = LuaDataParser.Parse(content, Limits);
        if (parsed.Error is { } error)
        {
            return Invalid($"Invalid or oversized Lua data at line {error.Line}, column {error.Column} ({error.Reason}).");
        }

        var values = parsed.Values!;
        var archive = values.TryGetValue("JOURNALATOR_ARCHIVE", out var stored) && stored is not LuaNil;
        if (!values.TryGetValue("JOURNALATOR_LOGS", out var value) || value is not LuaTable logs)
        {
            return Invalid(archive
                ? "This file contains a Journalator archive, not the supported uncompressed JOURNALATOR_LOGS."
                : "No uncompressed JOURNALATOR_LOGS table was found.");
        }

        if (Integer(logs, "Version") != 1)
        {
            return Invalid("Only uncompressed Journalator log version 1 is supported.");
        }

        if (PinnedLayouts.Refusal(values, "journalator") is { } drift) return drift;

        var read = ReadRows(logs, now);
        if (!read.TryGetResult(out var input)) return read.GetError();

        var characters = input.Rows.GroupBy(row => SourceKey(workspace, row.Name, row.Realm)).Take(MaxCharacters + 1).ToArray();
        if (characters.Length > MaxCharacters) return Invalid($"The file exceeds the limit of {MaxCharacters} Journalator characters.");
        if (characters.Length == 0) return Invalid("No supported Journalator auction rows were found.");

        return new JournalatorFile([.. characters.Select(character => new JournalatorFileCharacter(
            character.Key, character.First().Name, character.First().Realm, IdentifyRows(workspace, character.Key, character)))],
            input.Skipped, logs.Entries.Count(entry => IsUnknownSection(entry.Key)), archive);
    }

    static bool IsUnknownSection(LuaValue key) => key is not LuaString name || name.Value != "Version" && !_sections.Contains(name.Value);

    static Result<ParsedRows, ValidationResult> ReadRows(LuaTable logs, DateTimeOffset now)
    {
        var entries = new List<(string Section, LuaValue Value)>();
        foreach (var section in _sections)
        {
            var value = Field(logs, section);
            if (value is LuaNil) continue;
            if (value is not LuaTable table || !HasUniqueArrayKeys(table))
            {
                return Invalid($"Journalator {section} must be a table with unique positive integer keys.");
            }

            if (entries.Count + table.Entries.Count > MaxRows)
            {
                return Invalid($"The file exceeds the limit of {MaxRows:N0} Journalator rows.");
            }
            entries.AddRange(table.Entries.Select(entry => (section, entry.Value)));
        }

        var rows = entries.Select(entry => entry.Value is LuaTable row ? ReadRow(entry.Section, row, now) : null).OfType<JournalatorFileRow>().ToArray();
        return new ParsedRows(rows, entries.Count - rows.Length);
    }

    static bool HasUniqueArrayKeys(LuaTable table) =>
        table.Entries.All(entry => entry.Key is LuaNumber { Integer: > 0 }) &&
        table.Entries.Select(entry => entry.Key).Distinct().Count() == table.Entries.Count;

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

    static JournalatorRowKind? RowKind(string section, LuaTable row) => (section, Text(row, "invoiceType"), Text(row, "failedType")) switch
    {
        ("Invoices", "seller", _) => JournalatorRowKind.AuctionSale,
        ("Invoices", "buyer", _) => JournalatorRowKind.AuctionPurchase,
        ("Failures", _, "expired") => JournalatorRowKind.AuctionExpired,
        ("Failures", _, "cancelled") => JournalatorRowKind.AuctionCancelled,
        ("Posting", _, _) => JournalatorRowKind.AuctionPosted,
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

    sealed record ParsedRows(JournalatorFileRow[] Rows, int Skipped);

    sealed record JournalatorFileRow(string Name, string Realm, JournalatorLogRow Log);
}

public sealed record JournalatorFileCharacter(string Key, string Name, string Realm, JournalatorLogRow[] Rows);
