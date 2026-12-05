using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.CombatLogs;

public record CombatLogId(Guid Value) : EventSourceId<Guid>(Value)
{
    internal static CombatLogId For(WorkspaceId workspace, string hash) =>
        new(ObservationIdentifier.For("combat-log", workspace, hash));
}

public record CombatLogCapture(string Hash, DateTimeOffset? StartedAt, DateTimeOffset? EndedAt, bool Partial,
    CombatLogRaid[] Raids, CombatLogDeath[] Deaths)
{
    internal const int MaximumFiles = 20;
    internal const int MaximumFacts = 256;
    internal const int MaximumRaids = 24;
    internal const int MaximumCharacters = 16;
    internal const int MaximumLabel = 100;

    internal static CombatLogCapture From(string hash, bool partial, CombatLogRaid[] raids, CombatLogDeath[] deaths)
    {
        var times = deaths.Select(death => death.At).Concat(raids.SelectMany(raid => raid.Times())).ToArray();
        return new(hash, times.Length == 0 ? null : times.Min(), times.Length == 0 ? null : times.Max(), partial, raids, deaths);
    }

    internal bool HasObservations => Raids is { Length: > 0 } || Deaths is { Length: > 0 };

    internal bool IsValid() =>
        HasObservations && Hash is { Length: 64 } && Hash.All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f') &&
        Raids is { Length: <= MaximumRaids } && Deaths is { Length: <= MaximumFacts } &&
        Deaths.All(death => death is not null && OwnId(death.CharacterId) && death.At != default &&
            (death.Zone is null || IsLabel(death.Zone))) &&
        Raids.All(ValidRaid) && Deaths.Length + Raids.Sum(raid => raid.Uses.Length + raid.Attempts.Length) <= MaximumFacts &&
        From(Hash, Partial, Raids, Deaths) is var expected && StartedAt == expected.StartedAt && EndedAt == expected.EndedAt;

    static bool ValidRaid(CombatLogRaid? raid) => raid is not null && IsLabel(raid.Instance) && raid.EnteredAt != default &&
        (raid.LeftAt is null || raid.LeftAt >= raid.EnteredAt) && raid.CharacterIds is { Length: > 0 and <= MaximumCharacters } &&
        raid.CharacterIds.All(OwnId) && raid.CharacterIds.Distinct().Count() == raid.CharacterIds.Length &&
        raid.Uses is { Length: <= MaximumFacts } && raid.Uses.All(use => use is not null && use.ItemId > 0 &&
            raid.CharacterIds.Contains(use.CharacterId) && InRaid(use.At, raid)) &&
        raid.Attempts is { Length: <= MaximumFacts } && raid.Attempts.All(attempt => attempt is not null && IsLabel(attempt.Boss) &&
            InRaid(attempt.StartedAt, raid) && (attempt.EndedAt is { } end
                ? InRaid(end, raid) && end >= attempt.StartedAt && attempt.Success.HasValue
                : !attempt.Success.HasValue));

    static bool InRaid(DateTimeOffset at, CombatLogRaid raid) => at >= raid.EnteredAt && (raid.LeftAt is null || at <= raid.LeftAt);

    static bool OwnId(CharacterId? character) => character is not null && character != CharacterId.NotSet;

    internal static bool IsLabel(string? text) => text is { Length: > 0 and <= MaximumLabel } &&
        text.Any(char.IsLetter) && !text.Any(char.IsControl);
}

public record CombatLogRaid(string Instance, DateTimeOffset EnteredAt, DateTimeOffset? LeftAt, CharacterId[] CharacterIds,
    CombatLogUse[] Uses, CombatLogAttempt[] Attempts)
{
    internal IEnumerable<DateTimeOffset> Times() => new[] { EnteredAt, LeftAt ?? EnteredAt }
        .Concat(Uses.Select(use => use.At)).Concat(Attempts.SelectMany(attempt => new[] { attempt.StartedAt, attempt.EndedAt ?? attempt.StartedAt }));
}

public record CombatLogUse(CharacterId CharacterId, int ItemId, DateTimeOffset At);

public record CombatLogAttempt(string Boss, DateTimeOffset StartedAt, DateTimeOffset? EndedAt, bool? Success);

/// <summary>Own-character death evidence. No cause, level or killer is inferred.</summary>
public record CombatLogDeath(CharacterId CharacterId, DateTimeOffset At, string? Zone);
