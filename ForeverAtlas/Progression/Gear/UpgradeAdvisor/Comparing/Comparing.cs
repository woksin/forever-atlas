using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Progression.Gear.UpgradeScales;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Gear.UpgradeAdvisor.Comparing;

[ReadModel]
public record UpgradeComparison(
    UpgradeScaleId? ScaleId, bool HasWeights, bool IsDemo, int UnverifiedHoldings, UpgradeSlot[] Slots)
{
    public static ISubject<IEnumerable<UpgradeComparison>> GearUpgradesForCharacter(
        WorkspaceId workspaceId, CharacterId characterId, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
            models.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
            models.Observe<ItemInfo>(item => item.WorkspaceId == workspaceId),
            models.Observe<UpgradeScaleBook>(book => book.WorkspaceId == workspaceId),
            (characters, items, books) => Compare(characterId, characters, items, books.FirstOrDefault(), clock.GetUtcNow()))
        .AsLiveQuery();

    static IEnumerable<UpgradeComparison> Compare(CharacterId characterId, IEnumerable<CharacterDetail> characters,
        IEnumerable<ItemInfo> items, UpgradeScaleBook? book, DateTimeOffset now)
    {
        var roster = characters.ToArray();
        var target = roster.FirstOrDefault(character => character.Id == characterId);
        return target is null ? [] : [new UpgradeEvaluator(items, book?.ForCharacter(characterId), now).For(target, roster)];
    }
}

public record UpgradeSlot(int Slot, string Name, UpgradeItem? Equipped, bool ObservedEmpty, decimal? EquippedScore,
    UpgradeEvidence EquipmentEvidence, UpgradeCandidate[] Candidates);

public record UpgradeCandidate(UpgradeItem Item, CharacterId OwnerId, CharacterName Owner, string Location, long Quantity,
    bool MayBeSoulbound, UpgradeEvidence HoldingEvidence, decimal? Delta);

public record UpgradeItem(int ItemId, string? Name, decimal? Score, UpgradeEvidence StatsEvidence);

public record UpgradeEvidence(string Source, string Freshness, SectionCompleteness? Completeness, DateTimeOffset? ObservedAt)
{
    internal static UpgradeEvidence From(string source, SectionCompleteness? completeness, DateTimeOffset? observedAt, DateTimeOffset now) =>
        new(source, Knowledge.Of(completeness, observedAt, now), completeness, observedAt);
}
