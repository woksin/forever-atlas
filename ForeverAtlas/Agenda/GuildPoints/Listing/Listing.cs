using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.GuildPoints.Recording;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.GuildPoints.Listing;

public record GuildPointEntry(GuildPointBalance Balance, DateTimeOffset TypedAt)
{
    internal (CharacterId Owner, string Guild, GuildPointKind Kind, decimal Value, DateTimeOffset TypedAt) Identity() =>
        (Balance.OwnerId, Balance.GuildKey(), Balance.Kind, Balance.Value.Value, TypedAt);
}

public enum GuildPointAgeStatus
{
    Current = 0,
    Expired = 1,
    FutureDated = 2
}

static class GuildPointAge
{
    static readonly TimeSpan SummaryAge = TimeSpan.FromDays(14);

    internal static GuildPointRow Evaluate(GuildPointEntry entry, DateTimeOffset now) =>
        new(entry.Balance, entry.TypedAt, now, Classify(entry.TypedAt, now));

    static GuildPointAgeStatus Classify(DateTimeOffset typedAt, DateTimeOffset now)
    {
        if (typedAt > now) return GuildPointAgeStatus.FutureDated;
        return now - typedAt >= SummaryAge ? GuildPointAgeStatus.Expired : GuildPointAgeStatus.Current;
    }
}

[ReadModel]
public record GuildPointRow(GuildPointBalance Balance, DateTimeOffset TypedAt, DateTimeOffset EvaluatedAt, GuildPointAgeStatus Status)
{
    public static ISubject<IEnumerable<GuildPointRow>> GuildPointsHistory(
        WorkspaceId workspaceId, CharacterId characterId, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
            models.Observe<GuildPointsBook>(book => book.Id == workspaceId), AgeRefresh(),
            (books, _) => History(books.FirstOrDefault(), characterId, clock.GetUtcNow())).AsLiveQuery();

    public static ISubject<IEnumerable<GuildPointRow>> CurrentGuildPoints(WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
            models.Observe<GuildPointsBook>(book => book.Id == workspaceId),
            models.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId && character.RetiredAt == null),
            AgeRefresh(),
            (books, roster, _) => Current(books.FirstOrDefault(), roster.Select(character => character.Id).ToHashSet(), clock.GetUtcNow()))
            .AsLiveQuery();

    static IObservable<long> AgeRefresh() => Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1));

    static IEnumerable<GuildPointRow> History(GuildPointsBook? book, CharacterId characterId, DateTimeOffset now) =>
        (book?.Entries ?? []).Reverse()
            .Where(entry => entry.Balance.OwnerId == characterId)
            .OrderByDescending(entry => entry.TypedAt)
            .Select(entry => GuildPointAge.Evaluate(entry, now));

    static IEnumerable<GuildPointRow> Current(GuildPointsBook? book, HashSet<CharacterId> active, DateTimeOffset now) =>
        (book?.Entries ?? []).Reverse()
            .Where(entry => active.Contains(entry.Balance.OwnerId))
            .Select(entry => GuildPointAge.Evaluate(entry, now))
            .Where(row => row.Status == GuildPointAgeStatus.Current)
            .GroupBy(row => row.Balance.AccountKey()).Select(rows => rows.MaxBy(row => row.TypedAt)!)
            .OrderByDescending(row => row.TypedAt);
}

/// <summary>Player-entered history on the workspace stream; not observed or combined with any currency.</summary>
[ReadModel]
public record GuildPointsBook(WorkspaceId Id, GuildPointEntry[] Entries)
{
    internal const int MaximumEntries = 5_000;

    public static GuildPointsBook Reduce(GuildPointsRecorded recorded, GuildPointsBook? current, EventContext context)
    {
        var book = current ?? new GuildPointsBook(new(Guid.Parse(context.EventSourceId.Value)), []);
        var entry = new GuildPointEntry(recorded.Balance, recorded.TypedAt);
        return book.Entries.Any(row => row.Identity() == entry.Identity()) ? book : book with { Entries = [.. book.Entries, entry] };
    }

    public static GuildPointsBook? Reduce(WorkspaceDeleted deleted, GuildPointsBook? current) => null;
}
