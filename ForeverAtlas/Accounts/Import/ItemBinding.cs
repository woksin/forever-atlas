using System.Text.Json.Serialization;

namespace ForeverAtlas.Accounts.Import;

/// <summary>The kind shown on the slot tooltip. An omitted kind is unknown, even if the client reports a bound flag.</summary>
public enum ItemBinding
{
    [JsonStringEnumMemberName("soulbound")]
    Soulbound,
    [JsonStringEnumMemberName("bindOnEquip")]
    BindOnEquip,
    [JsonStringEnumMemberName("bindOnUse")]
    BindOnUse,
    [JsonStringEnumMemberName("account")]
    Account
}
