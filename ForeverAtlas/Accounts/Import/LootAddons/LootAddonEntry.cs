using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ForeverAtlas.Accounts.Import.LootAddons;

/// <summary>A minimized award or reserve; never carries the recipient string, raw item link or free text.</summary>
public sealed record LootAddonEntry(string RecordId, string Source, int ItemId, string? Date, string? Instance, string? Response, bool IsSoftReserve)
{
    static readonly string[] _instances =
    [
        "Molten Core", "Onyxia's Lair", "Blackwing Lair", "Zul'Gurub", "Ruins of Ahn'Qiraj", "Temple of Ahn'Qiraj", "Naxxramas",
        "Emerald Sanctum", "Lower Karazhan Halls", "Tower of Karazhan", "Upper Karazhan Halls", "Stormwind Vault", "Caverns of Time: Black Morass",
        "Blackrock Depths", "Blackrock Spire", "Dire Maul", "Scholomance", "Stratholme", "Scarlet Monastery", "Sunken Temple",
        "Karazhan", "Gruul's Lair", "Magtheridon's Lair", "Serpentshrine Cavern", "Tempest Keep", "Hyjal Summit", "Black Temple", "Sunwell Plateau"
    ];

    static readonly (string Alias, string Label)[] _responses =
    [
        ("MS", "Main spec"), ("Main Spec", "Main spec"), ("OS", "Off spec"), ("Off Spec", "Off spec"),
        ("SR", "Soft reserve"), ("Soft Reserve", "Soft reserve"), ("Need", "Need"), ("Greed", "Greed")
    ];

    internal static string? KnownInstance(string? value)
    {
        // RCL can append a difficulty in parentheses. Return only the fixed label, never the suffix.
        var name = value?.Split('(', 2)[0].Trim();
        return _instances.FirstOrDefault(instance => string.Equals(instance, name, StringComparison.OrdinalIgnoreCase));
    }

    internal static string? KnownResponse(string? value) => _responses
        .FirstOrDefault(response => string.Equals(response.Alias, value?.Trim(), StringComparison.OrdinalIgnoreCase)).Label;

    internal static LootAddonEntry Create(string source, int itemId, string? date, long timeKey, string? instance, string? response, bool reserve)
    {
        var key = FormattableString.Invariant($"{source}:{itemId}:{date}:{timeKey}:{reserve}");
        return new(Hash(key), source, itemId, date, instance, response, reserve);
    }

    // Record IDs deduplicate within each character stream, including after an owner ID is remapped by backup restore.
    internal static LootAddonEntry FromSourceKey(string source, string key, int itemId, string? date, string? instance, string? response, bool reserve) =>
        new(Hash(FormattableString.Invariant($"{source}:{reserve}:{key}")), source, itemId, date, instance, response, reserve);

    static string Hash(string key) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));

    internal bool IsValid() => LootAddonFile.IsSupported(Source) && ItemId > 0 && RecordId is { Length: 64 } && RecordId.All(Uri.IsHexDigit) &&
        (Date is null ? IsSoftReserve : DateOnly.TryParseExact(Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)) &&
        (!IsSoftReserve || Source == LootAddonFile.Gargul && Response is null) &&
        (Instance is null || _instances.Contains(Instance)) && (Response is null || _responses.Any(entry => entry.Label == Response));
}
