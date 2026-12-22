using System.Text.Json.Serialization;

namespace ForeverAtlas.Accounts.Import;

/// <summary>A client-reported total to repair at the last player-opened repairer. Not a current price.</summary>
public record ExportedRepairQuote(DateTimeOffset ObservedAt, [property: JsonRequired] long Copper)
{
    internal const long MaxClientCopper = 9_007_199_254_740_991;

    internal bool IsValid() => ObservedAt > DateTimeOffset.UnixEpoch && Copper is >= 0 and <= MaxClientCopper;
}
