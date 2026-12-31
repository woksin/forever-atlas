using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances;
using ForeverAtlas.Agenda.Mailbox.Waiting;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Localization;
using ForeverAtlas.Staleness;

namespace ForeverAtlas.Today.LoginRoute;

internal static class LoginRoutePlanner
{
    public static LoginRoutePlan Plan(LoginRouteSources sources, DateTimeOffset now, int repairThreshold)
    {
        var budget = sources.Advice?.Plan.AvailableMinutes;
        var reasons = LoginRouteReasons.From(sources, now, repairThreshold).ToLookup(reason => reason.CharacterId);
        var stops = (sources.Roster ?? []).Select(character => StopFor(character, reasons[character.Id], now)).OfType<RankedStop>()
            .OrderBy(stop => stop.Stale).ThenBy(stop => stop.VerifyOnly)
            .ThenBy(stop => RankOf(stop.Reasons[0])).ThenByDescending(stop => stop.IsMain)
            .ThenBy(stop => stop.Character.Id.Value.ToString(), StringComparer.Ordinal);
        var hearth = sources.Hearth?.ToDictionary(row => row.Id.Value, row => row.Reading);
        var fitted = Fit(stops, budget, now);
        return new(now, budget, hearth is null ? fitted :
            [.. fitted.Select(stop => stop with { Hearth = hearth.GetValueOrDefault(stop.CharacterId) })], sources.Unavailable);
    }

    static RankedStop? StopFor(CharacterDirectoryEntry character, IEnumerable<LoginCandidate> reasons, DateTimeOffset now)
    {
        var old = IsOld(character.LastObservedAt, now);
        var ordered = reasons.OrderBy(RankOf).ThenBy(reason => reason.Key, StringComparer.InvariantCulture);
        LoginCandidate[] rows = old
            ? [new(character.Id, "character", LoginReasonKind.OldCharacter, $"/characters/{character.Id.Value}", LoginPriority.Verify,
                EvidenceAt: character.LastObservedAt, Stale: true), .. ordered]
            : [.. ordered];
        if (rows.Length == 0) return null;

        var verifyOnly = rows[0].Priority == LoginPriority.Verify;
        var stale = old || (verifyOnly && rows.Any(row => row.Stale));
        return new(character, verifyOnly, stale, character.Roles?.Contains(CharacterRole.Main) == true, rows);
    }

    static LoginRouteStop[] Fit(IEnumerable<RankedStop> stops, int? remaining, DateTimeOffset now)
    {
        var result = new List<LoginRouteStop>();
        foreach (var stop in stops)
        {
            var (low, high) = RangeOf(stop);
            bool? fits = stop.VerifyOnly || remaining is null ? null : high <= remaining;
            if (fits is true) remaining -= high;
            result.Add(new(stop.Character.Id.Value, stop.Character.Name.Value, stop.Character.IsDemo, stop.VerifyOnly, stop.Stale,
                low, high, fits, [.. stop.Reasons.Select(reason => reason.Present(now))]));
        }
        return [.. result.OrderByDescending(stop => stop.Fits is true)];
    }

    // Switch and check: 1–2 plus 1–3 minutes. Use the advisor duration for a first pick, allowing 50% extra above it.
    static (int Low, int High) RangeOf(RankedStop stop) => !stop.VerifyOnly && stop.Reasons[0].AdviceMinutes is > 0 and var minutes
        ? (1 + minutes, 2 + (int)Math.Ceiling(1.5 * minutes)) : (2, 5);

    static (LoginPriority Priority, bool Stale, DateTimeOffset Deadline, int AdviceRank) RankOf(LoginCandidate reason) =>
        (reason.Priority, reason.Stale, reason.Deadline ?? DateTimeOffset.MaxValue, reason.AdviceRank ?? int.MaxValue);

    internal static bool IsOld(DateTimeOffset? at, DateTimeOffset now) => now - at > TimeSpan.FromDays(StalenessLimits.CharacterSectionDays);

    sealed record RankedStop(CharacterDirectoryEntry Character, bool VerifyOnly, bool Stale, bool IsMain, LoginCandidate[] Reasons);
}

internal enum LoginPriority { Expiring, Due, Upkeep, TodayPick, Verify }

internal sealed record LoginCandidate(CharacterId CharacterId, string Key, LoginReasonKind Kind, string Link, LoginPriority Priority,
    DateTimeOffset? Deadline = null, DateTimeOffset? EvidenceAt = null, DateTimeOffset? OtherObservedAt = null, bool Stale = false,
    bool SomeUndated = false, bool UsesFixture = false, string? Label = null, bool HasPlayerText = false, int? FreeSlots = null,
    int? TotalSlots = null, int? AdviceRank = null, int? AdviceMinutes = null, string? Eligibility = null, bool IsMailCollection = false,
    DateTimeOffset? DisplayAt = null)
{
    public EvidenceNote? Title { get; init; }
    public InstanceCapEstimate? InstanceCap { get; init; }
    public MailboxGold? MailGold { get; init; }

    public LoginRouteReason Present(DateTimeOffset now)
    {
        var oldest = OtherObservedAt < EvidenceAt ? OtherObservedAt : EvidenceAt;
        var newest = OtherObservedAt > EvidenceAt ? OtherObservedAt : EvidenceAt;
        return new(Key, Kind, Link, DisplayAt ?? Deadline, EvidenceAt, oldest, newest, (now - oldest)?.TotalSeconds, (now - newest)?.TotalSeconds,
            Priority == LoginPriority.Verify, Stale, SomeUndated, UsesFixture, Label, HasPlayerText, FreeSlots, TotalSlots, Eligibility, IsMailCollection) { Title = Title, InstanceCap = InstanceCap, MailGold = MailGold };
    }
}
