namespace ForeverAtlas.Accounts.Import;

/// <summary>A rounded remaining duration shown by the client for this slot, not a guarantee of eligibility.</summary>
public record GroupLootTradeWindow(int RemainingSeconds, DateTimeOffset ReadAt)
{
    internal const int MaximumSeconds = 86_400;

    internal bool IsValid(DateTimeOffset? observedAt) => RemainingSeconds is > 0 and <= MaximumSeconds &&
        ReadAt > DateTimeOffset.UnixEpoch && ReadAt <= observedAt && ReadAt <= DateTimeOffset.MaxValue.AddSeconds(-MaximumSeconds);
}
