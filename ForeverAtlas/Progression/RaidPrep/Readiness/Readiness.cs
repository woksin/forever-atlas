using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Availability.Listing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.RaidPrep.Readiness;

public record RaidPrepHolding(string Location, long? Quantity, string Knowledge, SectionCompleteness? Completeness, DateTimeOffset? ObservedAt)
{
    internal bool IsFresh => Knowledge == ForeverAtlas.Inventory.Holdings.Knowledge.Known;
}

public record RaidPrepItemReadiness(
    int ItemId,
    string ItemName,
    long RequiredQuantity,
    long? ObservedQuantity,
    long FreshUsableQuantity,
    bool IsReady,
    bool CanCollectMail,
    long? MissingQuantity,
    RaidPrepHolding[] Holdings);

public record RaidPrepManualCheck(int Index, string Text, bool IsChecked);

public record RaidPrepChecklist(
    RaidPrepAssignment Assignment,
    RaidPrepItemReadiness[] Items,
    RaidPrepManualCheck[] ManualChecks,
    int ReadyCount,
    int TotalCount)
{
    public ConsumableNeed[]? Substitutions { get; init; }
}

/// <summary>Readiness is recalculated from last observations. Only the checklist and manual checks are persisted.</summary>
[ReadModel]
public record RaidPrepOverview(WorkspaceId WorkspaceId, RaidPrepTemplate[] Templates, RaidPrepChecklist[] Checklists)
{
    public static ISubject<IEnumerable<RaidPrepOverview>> RaidPrepInWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        RaidPrepObservations.Books(workspaceId, models)
            .Select(book => book is not { Assignments.Length: > 0 }
                ? Observable.Return<IEnumerable<RaidPrepOverview>>([new(workspaceId, book?.Templates ?? [], [])])
                : RaidPrepObservations.Observe(book.Assignments, workspaceId, models, clock)
                    .Select(checklists => (IEnumerable<RaidPrepOverview>)[new(workspaceId, book.Templates, checklists)]))
            .Switch()
            .AsLiveQuery();
}

internal static class RaidPrepObservations
{
    internal static IObservable<RaidPrepBook?> Books(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<RaidPrepBook>(book => book.Id == workspaceId && !book.IsDeleted).Select(books => books.FirstOrDefault());

    internal static IObservable<RaidPrepChecklist[]> Observe(RaidPrepAssignment[] assignments, WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
            models.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
            models.Observe<WorkspaceAvailabilityPolicy>(policy => policy.WorkspaceId == workspaceId),
            ConsumableGroupBook.Observe(workspaceId, models),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (characters, _, groups, _) => (retired: characters.Where(character => character.RetiredAt is not null).Select(character => character.Id).ToHashSet(), groups))
            .Select(input => Observable.FromAsync(() => AccountSnapshot.Load(workspaceId, models, clock))
                .Select(snapshot => Evaluate(assignments, snapshot, input.retired, new GroupTargets(input.groups))))
            .Switch();

    static RaidPrepChecklist[] Evaluate(RaidPrepAssignment[] assignments, AccountSnapshot snapshot, IReadOnlySet<CharacterId> retired, GroupTargets groups)
    {
        var now = snapshot.Now;
        var assignedIds = assignments.Select(assignment => assignment.CharacterId).ToHashSet();
        var stock = snapshot.Characters.Where(character => assignedIds.Contains(character.Id))
            .ToDictionary(character => character.Id, character => RaidPrepStock.For(character, snapshot, now));
        var unknown = RaidPrepStock.For(null, null, now);
        return [.. assignments.Where(assignment => !retired.Contains(assignment.CharacterId))
            .Select(assignment => Evaluate(assignment, stock.GetValueOrDefault(assignment.CharacterId, unknown), groups))];
    }

    static RaidPrepChecklist Evaluate(RaidPrepAssignment assignment, RaidPrepStock stock, GroupTargets groups)
    {
        var items = assignment.Items.Where(item => !groups.Includes(item.ItemId)).Select(stock.Evaluate).ToArray();
        var needs = groups.Grouped(assignment.Items, item => item.ItemId)
            .Select(group => stock.Evaluate(group.Key, group.Max(item => item.RequiredQuantity))).ToArray();
        var checks = assignment.ManualItems.Select((text, index) => new RaidPrepManualCheck(index, text, assignment.CheckedItems.Contains(index))).ToArray();
        return new(assignment, items, checks, items.Count(item => item.IsReady) + needs.Count(need => need.Shortfall == 0) + checks.Count(check => check.IsChecked),
            items.Length + needs.Length + checks.Length) { Substitutions = needs };
    }
}
