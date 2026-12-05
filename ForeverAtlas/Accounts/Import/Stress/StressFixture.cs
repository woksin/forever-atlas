using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries.Recording;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Sources.Refreshing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Accounts.Import.Stress;

/// <summary>
/// Generates the synthetic stress workspace (B-390, ADR 0197) from events the product already has; it defines none.
/// Every value is arithmetic on an index, so two runs with the same profile and clock produce the same workspace, and
/// every name, alias, source and market says it is synthetic. Nothing here is game data (ADR 0023).
/// </summary>
internal static class StressFixture
{
    // Above the demo fixture's and the synthetic catalog's item ids, so no stress stack borrows a sample name or price.
    internal const int FirstItemId = 9_700_001;

    /// <summary>The market the stress prices are recorded in. No provider discovers it, so no real price can land in it.</summary>
    internal static readonly DiscoveredMarket StressMarket = new(
        "synthetic-stress", new("SYNTHETIC", "Stress fixture", "Synthetic"), "Synthetic stress market (not real data)");

    static readonly string[] _classes = ["Mage", "Rogue", "Priest", "Warrior", "Hunter", "Druid"];
    static readonly string[] _categories = [ItemCategories.Material, ItemCategories.Consumable, ItemCategories.Gear, ItemCategories.Other];

    /// <summary>
    /// The events of the stress workspace, oldest first, in groups small enough to append one at a time.
    /// </summary>
    /// <param name="profile">How large the workspace is.</param>
    /// <param name="now">The moment the newest observations are dated from.</param>
    /// <returns>The groups of events.</returns>
    internal static IEnumerable<IReadOnlyList<EventForEventSourceId>> Batches(StressProfile profile, DateTimeOffset now)
    {
        var workspace = StressWorkspace.Id;
        yield return [new(workspace, new WorkspaceCreated(StressWorkspace.Name, true)), .. ItemInfoEvents(workspace, profile, now)];

        for (var week = profile.HistoryWeeks; week >= 1; week--)
        {
            yield return ImportEvents(workspace, History(profile, week, now.AddDays(-7 * week)));
        }

        // One character at a time: each carries thousands of stacks, and one append should stay a modest size.
        var latest = Latest(profile, now.AddHours(-1));
        foreach (var character in latest.Characters)
        {
            var single = latest with { BatchId = $"stress:latest:{character.SourceCharacterKey.Value}", Characters = [character] };
            yield return ImportEvents(workspace, single);
        }

        foreach (var week in MarketWeeks(profile, now))
        {
            yield return week;
        }

        foreach (var month in LedgerMonths(workspace, profile, now))
        {
            yield return month;
        }
    }

    internal static int ItemId(int index) => FirstItemId + index;

    internal static string CharacterKey(int index) => $"stress-character-{index + 1:000}";

    static EventForEventSourceId[] ImportEvents(WorkspaceId workspace, AccountExport export) =>
        [.. ImportTranslation.Translate(workspace, export, isDemo: true), WorkspaceImportIndexed.For(workspace, export)];

    static IEnumerable<EventForEventSourceId> ItemInfoEvents(WorkspaceId workspace, StressProfile profile, DateTimeOffset now)
    {
        var items = Enumerable.Range(0, profile.DistinctItems)
            .Select(index => (Id: ItemInfoId.For(workspace, ItemId(index)), Item: new ItemInfoObservation(
                ItemId(index), now.AddHours(-1), $"Synthetic stress item {index + 1:00000}", StackSize: 20, VendorSellCopper: 1 + (index % 500))))
            .ToArray();
        return
        [
            .. items.Select(item => new EventForEventSourceId(item.Id, new ItemInfoObserved(workspace, item.Item))),
            new(workspace, new WorkspaceItemInfoIndexed([.. items.Select(item => new WorkspaceItemInfoEntry(item.Id.Value, item.Item.ObservedAt))]))
        ];
    }

    static AccountExport Export(string batch, long generation, DateTimeOffset at, IEnumerable<ExportedCharacter> characters) => new(
        1, batch, "synthetic-stress-device", StressWorkspace.Alias, new(StressWorkspace.Source, "1", generation),
        new("Synthetic stress fixture", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), at, characters);

    // An earlier weekly import: who exists and what gold they held. Stacks are only in the latest import, as the read
    // side keeps one inventory snapshot per character and older ones would add events without adding rows.
    static AccountExport History(StressProfile profile, int week, DateTimeOffset at) => Export(
        $"stress:week:{week:000}", profile.HistoryWeeks - week + 1, at,
        Enumerable.Range(0, profile.Characters).Select(index => Character(index, at, new(
            Currency: new(SectionCompleteness.Complete, at, new Copper(Gold(index, week)))))));

    static AccountExport Latest(StressProfile profile, DateTimeOffset at) => Export(
        "stress:latest", profile.HistoryWeeks + 1, at,
        Enumerable.Range(0, profile.Characters).Select(index => Character(index, at, new(
            Bags: new(SectionCompleteness.Complete, at, Stacks(profile, index, "bag", 0)),
            Bank: new(SectionCompleteness.Complete, at, Stacks(profile, index, "bank", 1)),
            Currency: new(SectionCompleteness.Complete, at, new Copper(Gold(index, 0)))))));

    static ExportedCharacter Character(int index, DateTimeOffset at, ExportedSections sections) => new(
        CharacterKey(index), $"Stress {index + 1:000}", _classes[index % _classes.Length], null, 1 + (index % 60),
        index % 2 == 0 ? "Horde" : "Alliance", at, sections);

    static long Gold(int character, int week) => 10_000L * (1 + character) + (997L * week * (1 + (character % 7)));

    // Two stacks of most items, so a section groups to roughly half as many holdings as it has stacks, and neighbouring
    // characters overlap on most items, so an item's totals span many owners.
    static ObservedItem[] Stacks(StressProfile profile, int character, string container, int section) =>
    [
        .. Enumerable.Range(0, profile.StacksPerSection).Select(slot => new ObservedItem(
            ItemId(((slot / 2) + (character * 37) + (section * 11)) % profile.DistinctItems),
            $"{container}:{slot / 36}:{(slot % 36) + 1}",
            1 + ((slot + character) % 20)))
    ];

    static IEnumerable<IReadOnlyList<EventForEventSourceId>> MarketWeeks(StressProfile profile, DateTimeOffset now)
    {
        if (profile.MarketItems == 0 || profile.MarketDays == 0) yield break;

        var source = new FixtureMarketProvider().Descriptor;
        for (var oldest = profile.MarketDays - 1; oldest >= 0; oldest -= 7)
        {
            var days = Enumerable.Range(Math.Max(0, oldest - 6), Math.Min(7, oldest + 1)).Reverse().ToArray();
            var batch = new MarketBatch(StressMarket, now.AddDays(-days[^1]).AddHours(-2), FixtureMarketProvider.SchemaVersion,
            [
                .. Enumerable.Range(0, profile.MarketItems).Select(index => new ItemSnapshots(
                    ItemId(index), $"Synthetic stress item {index + 1:00000}", _categories[index % _categories.Length],
                    [.. days.Select(day => Snapshot(index, day, now))]))
            ]);
            yield return [.. MarketBatchTranslation.Translate(source, MarketBatchValidation.Validate(batch, now))];
        }
    }

    static ObservedSnapshot Snapshot(int item, int daysAgo, DateTimeOffset now)
    {
        // A slow wave around a per-item base price: enough movement for change and volatility figures to be computed.
        var ask = 100L + (item * 13) + ((daysAgo * 7 + item) % 90);
        return new(now.AddDays(-daysAgo).AddHours(-2), ask, ask + 5, 5 + (item % 20), 20 + ((item + daysAgo) % 200), null);
    }

    static IEnumerable<IReadOnlyList<EventForEventSourceId>> LedgerMonths(WorkspaceId workspace, StressProfile profile, DateTimeOffset now)
    {
        if (profile.LedgerEntriesPerDay == 0) yield break;

        foreach (var month in Enumerable.Range(0, profile.MarketDays).Reverse().Chunk(30))
        {
            yield return
            [
                .. month.SelectMany(day => Enumerable.Range(0, profile.LedgerEntriesPerDay).Select(entry =>
                {
                    var owner = CharacterId.For(workspace, StressWorkspace.Alias, CharacterKey((day + entry) % profile.Characters));
                    var income = entry % 2 == 0;
                    return new EventForEventSourceId(LedgerEntryId.New(), new LedgerEntryRecorded(
                        workspace, owner, income ? CashDirection.Income : CashDirection.Expense,
                        income ? LedgerCategory.AuctionSale : LedgerCategory.Repairs,
                        new Copper(500 + (day * 3) + (entry * 41)), now.AddDays(-day).AddMinutes(-(entry * 17) - 5),
                        "Synthetic stress entry"));
                }))
            ];
        }
    }
}
