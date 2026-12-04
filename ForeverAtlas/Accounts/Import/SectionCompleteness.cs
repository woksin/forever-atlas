using System.Text.Json.Serialization;

namespace ForeverAtlas.Accounts.Import;

public enum SectionCompleteness
{
    [JsonStringEnumMemberName("unknown")]
    Unknown,

    [JsonStringEnumMemberName("partial")]
    Partial,

    [JsonStringEnumMemberName("complete")]
    Complete
}
