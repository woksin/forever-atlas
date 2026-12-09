using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.SoftReserves.Clearing;
using ForeverAtlas.Agenda.SoftReserves.Setting;
using ForeverAtlas.Farming.LootLog.OwnLoot;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.SoftReserves.Listing;

public record SoftReserveMemo(SoftReserveDetails Details, DateTimeOffset NotedAt);

[ReadModel]
public record SoftReserveBook(WorkspaceId Id, SoftReserveMemo[] Entries)
{
    internal const int MaximumEntries = 500;

    internal SoftReserveMemo? Find(SoftReserveKey key) => Entries.FirstOrDefault(entry => entry.Details.Key.Identity() == key.Identity());

    public static SoftReserveBook Reduce(SoftReserveSet set, SoftReserveBook? current, EventContext context)
    {
        var identity = set.Details.Key.Identity();
        var entries = (current?.Entries ?? []).Where(entry => entry.Details.Key.Identity() != identity);
        return new(new(Guid.Parse(context.EventSourceId.Value)), [.. entries, new(set.Details, set.NotedAt)]);
    }

    public static SoftReserveBook? Reduce(SoftReserveCleared cleared, SoftReserveBook? current) => current is null ? null : current with
    {
        Entries = [.. current.Entries.Where(entry => entry.Details.Key.Identity() != cleared.Key.Identity())]
    };

    public static SoftReserveBook? Reduce(WorkspaceDeleted deleted, SoftReserveBook? current) => null;
}

[ReadModel]
public record SoftReserveStatus(SoftReserveMemo Memo, DateTimeOffset? SeenInOwnLootAt)
{
    public static ISubject<IEnumerable<SoftReserveStatus>> SoftReservesForCharacter(
        WorkspaceId workspaceId, CharacterId characterId, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
            models.Observe<SoftReserveBook>(book => book.Id == workspaceId),
            models.Observe<CharacterOwnLoot>(loot => loot.WorkspaceId == workspaceId && loot.Id == characterId),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (books, loot, _) => Evaluate(books.FirstOrDefault()?.Entries ?? [], characterId, loot.FirstOrDefault(), clock.GetUtcNow())).AsLiveQuery();

    internal static IEnumerable<SoftReserveStatus> Evaluate(SoftReserveMemo[] entries, CharacterId characterId, CharacterOwnLoot? loot, DateTimeOffset now)
    {
        var byItem = loot is not null && loot.Id == characterId ? loot.Evidence.Rows.ToLookup(row => row.ItemId) : null;
        return [.. entries.Where(entry => entry.Details.Key.OwnerId == characterId)
            .OrderByDescending(entry => entry.Details.Key.WeekOf).ThenBy(entry => entry.Details.RaidOn)
            .ThenBy(entry => entry.Details.Key.Raid, StringComparer.OrdinalIgnoreCase)
            .Select(entry => new SoftReserveStatus(entry, SeenAt(entry, now, byItem)))];
    }

    static DateTimeOffset? SeenAt(SoftReserveMemo memo, DateTimeOffset now, ILookup<int, OwnLootReceipt>? ownLoot) =>
        memo.Details.Key.ItemId is { } itemId && ownLoot is not null
            ? ownLoot[itemId].Select(row => row.At).Where(at => at > memo.NotedAt && at <= now &&
                at >= memo.Details.Key.WeekOf && at < memo.Details.Key.WeekOf.AddDays(7)).Select(at => (DateTimeOffset?)at).Min()
            : null;
}
