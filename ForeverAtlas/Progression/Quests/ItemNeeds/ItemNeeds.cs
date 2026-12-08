using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Stock.Claims;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Quests.ItemNeeds;

public record QuestItemObjective(int QuestId, string QuestTitle, int Objective, string Text, int? ItemId, int? Have, int? Need, bool? Finished)
{
    internal bool IsValid() => QuestId > 0 && Objective is > 0 and <= 32 &&
        QuestTitle is not null && ExportedTalents.IsPlainText(QuestTitle, 256) && Text is not null && ExportedTalents.IsPlainText(Text, 256) &&
        (ItemId is null or > 0) && (Have is null or (>= 0 and <= 1_000_000)) && (Need is null or (>= 0 and <= 1_000_000));
}

public record ExportedQuestItemNeeds(int Version, DateTimeOffset ObservedAt, QuestItemObjective[] Rows)
{
    public const int MaximumRows = 128;

    internal bool IsValid() => Version == 1 && ObservedAt > DateTimeOffset.UnixEpoch && Rows is { Length: <= MaximumRows } &&
        Rows.All(row => row is not null && row.IsValid()) && Rows.DistinctBy(row => (row.QuestId, row.Objective)).Count() == Rows.Length;

    internal ExportedQuestItemNeeds Merge(ExportedQuestItemNeeds? prior) => prior is null || ObservedAt > prior.ObservedAt ? this : prior;
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("quest-item-needs-observed")]
public record QuestItemNeedsObserved(ImportBatchId ImportBatchId, ExportedQuestItemNeeds Evidence);

public record AltQuestItemObjective(CharacterId CharacterId, string CharacterName, DateTimeOffset ObservedAt, QuestItemObjective Objective)
{
    static readonly TimeSpan _maximumClaimAge = TimeSpan.FromDays(14);

    internal bool ClaimsStockAt(DateTimeOffset now) =>
        Objective.ItemId.HasValue && Objective.Need != 0 && ObservedAt <= now && now - ObservedAt <= _maximumClaimAge;

    internal static IEnumerable<AltQuestItemObjective> From(IEnumerable<CharacterDetail> characters, DateTimeOffset now) => characters
        .Where(character => character.RetiredAt is null && character.QuestItemNeeds?.ObservedAt <= now)
        .SelectMany(character => character.QuestItemNeeds!.Rows.Select(row => new AltQuestItemObjective(
            character.Id, character.Name.Value, character.QuestItemNeeds!.ObservedAt, row)));
}

public record QuestItemBalance(int ItemId, long? Required, long? ObservedHeld, long? Shortfall);

[ReadModel]
public record QuestItemNeedView(AltQuestItemObjective[] Objectives, QuestItemBalance[] Items)
{
    public static async Task<QuestItemNeedView> QuestItemNeedsInWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock)
    {
        if (await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false, IsDemo: false })
            return new([], []);
        var snapshot = await AccountSnapshot.Load(workspaceId, models, clock);
        var objectives = AltQuestItemObjective.From(snapshot.Characters, snapshot.Now).ToArray();
        var holdings = new StockHoldings(snapshot);
        return new(objectives, [.. objectives.Where(row => row.Objective.ItemId.HasValue).GroupBy(row => row.Objective.ItemId!.Value)
            .OrderBy(group => group.Key).Select(group => Balance(group.Key, group, holdings))]);
    }

    static QuestItemBalance Balance(int itemId, IEnumerable<AltQuestItemObjective> rows, StockHoldings holdings)
    {
        var required = rows.Any(row => row.Objective.Need is null) ? (long?)null : rows.Sum(row => (long)row.Objective.Need!.Value);
        var stock = holdings.BagsAndBank(itemId);
        var observed = stock.Where(StockHoldings.HasDatedQuantity).ToArray();
        var held = observed.Length == 0 ? (long?)null : observed.Sum(section => section.Quantity!.Value);
        var known = observed.Length == stock.Length && stock.All(section => StockHoldings.IsComplete(section) && StockHoldings.IsFresh(section));
        return new(itemId, required, held, known && required is { } need && held is { } quantity ? Math.Max(0, need - quantity) : null);
    }
}
