using System.Reactive.Linq;
using System.Text.Json.Serialization;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Exporting;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Recap.TimeCapsules.Listing;

[ReadModel]
[LocalOperation(LocalAccess.Owner)]
public record TimeCapsuleList(CapsuleRow[] Capsules)
{
    [NotAnExport("The owner's private capsules, with sealed notes withheld.")]
    public static ISubject<TimeCapsuleList> TimeCapsulesInWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        CapsuleReads.Observe(workspaceId, models, clock)
            .Select(rows => new TimeCapsuleList([.. rows.Select(read => read.Row)]))
            .Scan((previous, current) => previous.Capsules.SequenceEqual(current.Capsules) ? previous : current)
            .DistinctUntilChanged().AsLiveQuery();
}

public record CapsuleRow(TimeCapsuleId Id, DateOnly? OpensOn, string? CharacterName, int? Level,
    bool IsOpen, bool CharacterRemoved,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Note);

internal sealed record CapsuleRead(CapsuleRow Row, bool RecentlyOpened);

internal static class CapsuleReads
{
    const int RecentDays = 7;

    internal static IObservable<CapsuleRead[]> Observe(WorkspaceId workspace, IReadModels models, TimeProvider clock)
    {
        if (workspace is null || workspace == WorkspaceId.NotSet) return Observable.Return(Array.Empty<CapsuleRead>());
        return models.Observe<WorkspaceContents>(contents => contents.Id == workspace)
            .CombineLatest(models.Observe<TimeCapsuleBook>(book => book.Id == workspace),
                (contents, books) => (Workspace: contents.SingleOrDefault(), Book: books.SingleOrDefault()))
            .Select(state => CapsuleRules.Active(state.Workspace, workspace) && state.Book is { Capsules.Length: > 0 } book
                ? ObserveTargets(state.Workspace!, book, models, clock)
                : Observable.Return(Array.Empty<CapsuleRead>())).Switch();
    }

    static IObservable<CapsuleRead[]> ObserveTargets(WorkspaceContents contents, TimeCapsuleBook book,
        IReadModels models, TimeProvider clock)
    {
        var targets = new CapsuleRoster(contents);
        var ids = book.Capsules.Select(capsule => capsule.LevelTarget?.CharacterId).OfType<CharacterId>()
            .SelectMany(targets.Members).Distinct().ToArray();
        var roster = ids.Length == 0 ? Observable.Return(Enumerable.Empty<CharacterDirectoryEntry>()) :
            models.Observe<CharacterDirectoryEntry>(row => row.WorkspaceId == contents.Id && ids.Contains(row.Id));
        var played = ids.Length == 0 ? Observable.Return(Enumerable.Empty<CharacterPlayedTime>()) :
            models.Observe<CharacterPlayedTime>(row => row.WorkspaceId == contents.Id && ids.Contains(row.Id));
        return roster.CombineLatest(played, (characters, history) => (Characters: characters.ToDictionary(row => row.Id), History: history.ToDictionary(row => row.Id)))
            .CombineLatest(Observable.Interval(TimeSpan.FromMinutes(1)).StartWith(0L).Select(_ => clock.GetUtcNow()),
                (sources, now) => book.Capsules.Reverse().Select(capsule =>
                {
                    var level = capsule.LevelTarget?.CharacterId is { } id
                        ? targets.Evidence(id, member => new(sources.Characters.GetValueOrDefault(member), sources.History.GetValueOrDefault(member)))
                        : null;
                    return Present(capsule, level, now);
                }).ToArray());
    }

    internal static CapsuleRead Present(TimeCapsule capsule, CapsuleLevelEvidence? level, DateTimeOffset now) =>
        capsule.OpensOn is { } date ? PresentDate(capsule, date, now) : PresentLevel(capsule, level, now);

    static CapsuleRead PresentDate(TimeCapsule capsule, DateOnly date, DateTimeOffset now)
    {
        var zone = CapsuleRules.FindZone(capsule.OpeningTimeZone) ?? TimeZoneInfo.Utc;
        var days = CapsuleRules.Day(now, zone).DayNumber - date.DayNumber;
        return Result(capsule, days >= 0, false, days is >= 0 and < RecentDays);
    }

    static CapsuleRead PresentLevel(TimeCapsule capsule, CapsuleLevelEvidence? level, DateTimeOffset now)
    {
        var target = capsule.LevelTarget!;
        if (target.CharacterId is null) return Result(capsule, true, true, false);
        if (level?.HasReached(target.Level) != true) return Result(capsule, false, false, false);
        var recent = level.ReachedAt(target.Level) is { } reached && reached <= now && now - reached < TimeSpan.FromDays(RecentDays);
        return Result(capsule, true, false, recent);
    }

    static CapsuleRead Result(TimeCapsule capsule, bool open, bool removed, bool recent) =>
        new(new(capsule.Id, capsule.OpensOn, capsule.LevelTarget?.CharacterName, capsule.LevelTarget?.Level,
            open, removed, open ? capsule.Note.Value : null), recent);
}
