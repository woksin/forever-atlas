using System.Text.Json;
using System.Text.Json.Serialization;
using ForeverAtlas.Progression.Gear.Targets;

namespace ForeverAtlas.Groups.LootProfile;

// The file contract: use only these explicit DTOs, never a roster entry, read model or general export serializer.
sealed record LootProfile
{
    // Omit disabled sections, not unknown values within an enabled section.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LootProfileIdentity? Identity { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LootProfileEquipment? Equipped { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LootProfileTarget[]? Targets { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LootProfileDeltas? UpgradeDeltas { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? SimDelta { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LootProfileWins? Wins { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LootProfileAttendance? Attendance { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public DateOnly? ValidUntil { get; init; }

    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter<GearTargetHorizon>(JsonNamingPolicy.CamelCase) }
    };

    [JsonPropertyOrder(-4)] public string Format => "forever-atlas.loot-profile/1";
    [JsonPropertyOrder(-3)] public int SchemaVersion => 1;
    [JsonPropertyOrder(-2)] public bool SelfReported => true;
    [JsonPropertyOrder(-1)] public bool Verifiable => false;

    public byte[] ToJson() => JsonSerializer.SerializeToUtf8Bytes(this, _json);
}

sealed record LootProfileIdentity(string Name, string? Realm, string? Class, string? Spec);
sealed record LootProfileEquipment(DateTimeOffset? ObservedAt, int? AgeDays, LootProfileSlot[]? Slots);
sealed record LootProfileSlot(int Slot, int ItemId);
sealed record LootProfileTarget(int Slot, int ItemId, int? Rank, GearTargetHorizon? Horizon);
sealed record LootProfileDeltas(string? ScaleName, string Method, string[] NotModeled, LootProfileDelta[] Targets);
sealed record LootProfileDelta(int Slot, int ItemId, decimal? Delta);
sealed record LootProfileWins(int Weeks, LootProfileWin[] Entries);
sealed record LootProfileWin(int ItemId, string? ItemName, DateOnly WonOn, int? CurrentRank, string Source);
sealed record LootProfileAttendance(LootProfileWeek[]? Weeks);
sealed record LootProfileWeek(DateOnly StartsOn, DateOnly EndsOn, string? Evidence);
