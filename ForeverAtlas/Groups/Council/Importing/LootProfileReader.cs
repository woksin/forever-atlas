using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ForeverAtlas.Groups.LootProfile;
using ForeverAtlas.Progression.Gear.Targets;
using Profile = ForeverAtlas.Groups.LootProfile.LootProfile;

namespace ForeverAtlas.Groups.Council.Importing;

internal static class LootProfileReader
{
    internal const int MaxBytes = 256 * 1024;
    static readonly UTF8Encoding _utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    static readonly JsonDocumentOptions _document = new() { MaxDepth = 12, AllowDuplicateProperties = false };
    static readonly JsonSerializerOptions _json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        NumberHandling = JsonNumberHandling.Strict,
        Converters = { new HorizonReader() }
    };

    internal static Profile? Read(string? contents)
    {
        try
        {
            if (contents is null || contents.Length > MaxBytes || _utf8.GetByteCount(contents) > MaxBytes) return null;
            using var file = JsonDocument.Parse(contents, _document);
            var root = file.RootElement;
            if (!ValidEnvelope(root)) return null;
            var profile = root.Deserialize<Profile>(_json);
            return profile is not null && ValidSections(profile) ? profile : null;
        }
        catch (Exception error) when (error is JsonException or EncoderFallbackException or InvalidOperationException or ArgumentException)
        {
            // Never surface a JSON path, file text, or an attempted field value in a diagnostic or refusal.
            return null;
        }
    }

    static bool ValidEnvelope(JsonElement root) => root.ValueKind == JsonValueKind.Object && HeaderMatches(root) &&
        root.EnumerateObject().Count() > 4 && !root.EnumerateObject().Any(property => property.Value.ValueKind == JsonValueKind.Null);

    static bool HeaderMatches(JsonElement root) =>
        Has(root, "format", JsonValueKind.String, out var format) && format.GetString() == "forever-atlas.loot-profile/1" &&
        Has(root, "schemaVersion", JsonValueKind.Number, out var version) && version.TryGetInt32(out var value) && value == 1 &&
        Has(root, "selfReported", JsonValueKind.True, out _) && Has(root, "verifiable", JsonValueKind.False, out _);

    static bool Has(JsonElement root, string member, JsonValueKind kind, out JsonElement value) =>
        root.TryGetProperty(member, out value) && value.ValueKind == kind;

    static bool ValidSections(Profile profile) => ValidGear(profile) && ValidHistory(profile) &&
        (profile.Identity is null || Plain(profile.Identity.Name, 128) && OptionalText(profile.Identity.Realm) &&
            OptionalText(profile.Identity.Class) && OptionalText(profile.Identity.Spec)) &&
        profile.SimDelta is null or (>= -1_000_000_000 and <= 1_000_000_000);

    static bool ValidGear(Profile profile) => ValidEquipment(profile.Equipped) && ValidDeltas(profile.UpgradeDeltas) &&
        (profile.Targets is not { } targets || targets.All(row => row is { ItemId: > 0, Rank: null or > 0 } && ValidSlot(row.Slot)) &&
            targets.Select(row => (row.Slot, row.ItemId)).Distinct().Count() == targets.Length);

    static bool ValidEquipment(LootProfileEquipment? equipped) => (equipped?.AgeDays is null or >= 0) &&
        (equipped?.Slots is not { } slots || slots.All(row => row is { ItemId: > 0 } && ValidSlot(row.Slot)) &&
            slots.Select(row => row.Slot).Distinct().Count() == slots.Length);

    static bool ValidDeltas(LootProfileDeltas? deltas) => deltas is null || OptionalText(deltas.ScaleName) && Plain(deltas.Method, 256) &&
        deltas.NotModeled.All(text => Plain(text, 256)) && deltas.Targets.All(row => row is { ItemId: > 0 } && ValidSlot(row.Slot)) &&
        deltas.Targets.Select(row => (row.Slot, row.ItemId)).Distinct().Count() == deltas.Targets.Length;

    static bool ValidHistory(Profile profile) =>
        (profile.Wins is not { } wins || wins.Weeks is >= 1 and <= LootProfileRequest.MaximumWinsWeeks &&
            wins.Entries.All(row => row is { ItemId: > 0, CurrentRank: null or > 0, Source: "lootAddon" or "lootChat" } && OptionalText(row.ItemName))) &&
        (profile.Attendance?.Weeks is not { } weeks ||
            weeks.All(row => row is { Evidence: null or "raidObserved" or "captureOnly" } && row.EndsOn >= row.StartsOn) &&
            weeks.Select(row => row.StartsOn).Distinct().Count() == weeks.Length);

    static bool ValidSlot(int slot) => slot is >= 1 and <= 19;
    static bool OptionalText(string? value) => value is null || Plain(value, 256);
    static bool Plain(string? value, int max) => value is { Length: > 0 } && value.Length <= max && !value.Any(char.IsControl);

    sealed class HorizonReader : JsonConverter<GearTargetHorizon>
    {
        public override GearTargetHorizon Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.GetString() switch
        {
            "final" => GearTargetHorizon.Final,
            "untilNextTier" => GearTargetHorizon.UntilNextTier,
            "stopgap" => GearTargetHorizon.Stopgap,
            _ => throw new JsonException(),
        };

        public override void Write(Utf8JsonWriter writer, GearTargetHorizon value, JsonSerializerOptions options) => throw new NotSupportedException();
    }
}
