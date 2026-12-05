using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.GuildPoints.Recording;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.GuildPoints.Listing;

public record GuildPointEntry(GuildPointBalance Balance, DateTimeOffset TypedAt)
{
    internal static readonly TimeSpan SummaryAge = TimeSpan.FromDays(14);

    internal (CharacterId Owner, string Guild, GuildPointKind Kind, decimal Value, DateTimeOffset TypedAt) Identity() =>
        (Balance.OwnerId, Balance.GuildKey(), Balance.Kind, Balance.Value.Value, TypedAt);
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

    public static ISubject<IEnumerable<GuildPointEntry>> GuildPointsHistory(WorkspaceId workspaceId, CharacterId characterId, IReadModels models) =>
        models.Observe<GuildPointsBook>(book => book.Id == workspaceId)
            .Select(books => books.SelectMany(book => book.Entries).Where(entry => entry.Balance.OwnerId == characterId)
                .Reverse().OrderByDescending(entry => entry.TypedAt)).AsLiveQuery();

    public static ISubject<IEnumerable<GuildPointEntry>> CurrentGuildPoints(WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
            models.Observe<GuildPointsBook>(book => book.Id == workspaceId),
            models.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId && character.RetiredAt == null),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (books, roster, _) => Current(books.FirstOrDefault(), roster.Select(character => character.Id).ToHashSet(), clock.GetUtcNow()))
            .AsLiveQuery();

    static IEnumerable<GuildPointEntry> Current(GuildPointsBook? book, HashSet<CharacterId> active, DateTimeOffset now) =>
        (book?.Entries ?? []).Reverse()
            .Where(entry => now - entry.TypedAt < GuildPointEntry.SummaryAge && entry.TypedAt <= now && active.Contains(entry.Balance.OwnerId))
            .GroupBy(entry => entry.Balance.AccountKey()).Select(entries => entries.MaxBy(entry => entry.TypedAt)!)
            .OrderByDescending(entry => entry.TypedAt);
}
