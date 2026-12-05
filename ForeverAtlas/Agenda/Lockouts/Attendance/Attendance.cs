using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.Lockouts.Attendance;

/// <summary>Own raid observations, grouped into weeks by the character's current regional reset rule.</summary>
[ReadModel]
public record RaidAttendance(CharacterId CharacterId, DateTimeOffset AsOf, int Period)
{
    public const int MaxPeriod = 99;

    public bool IsAvailable { get; init; }
    public string? ScheduleVersion { get; init; }
    public int? NotObservedWeeks { get; init; }
    public bool HasEarlier { get; init; }
    public RaidAttendanceWeek[] Weeks { get; init; } = [];

    public static ISubject<RaidAttendance> RaidAttendanceForCharacter(
        WorkspaceId workspaceId, CharacterId characterId, int period, IReadModels models, TimeProvider clock)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(period);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(period, MaxPeriod);

        return Observable.CombineLatest(
            models.Observe<CharacterDirectoryEntry>(row => row.WorkspaceId == workspaceId && row.Id == characterId),
            models.Observe<RaidAttendanceEvidence>(row => row.WorkspaceId == workspaceId && row.Id == characterId),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (roster, evidence, _) => AttendanceWeeks.For(new(characterId, clock.GetUtcNow(), period), roster.SingleOrDefault(), evidence.SingleOrDefault()))
            .AsLiveQuery();
    }
}

public record RaidAttendanceWeek(DateTimeOffset StartsAt, DateTimeOffset EndsAt, DateTimeOffset? CapturedAt, RaidAttendanceRow[] Raids);

public record RaidAttendanceRow(
    string? Name, int? InstanceId, int? DifficultyId, string? Difficulty, DateTimeOffset? EnteredAt, DateTimeOffset? LockoutSeenAt);
