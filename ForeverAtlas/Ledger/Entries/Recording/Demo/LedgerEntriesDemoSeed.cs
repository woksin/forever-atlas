using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Ledger.Entries.Recording.Demo;

/// <summary>The demo's two sample ledger entries: one sale for the tailor and one training fee for the courier.</summary>
public sealed class LedgerEntriesDemoSeed : IDemoSeed
{
    public int Position => 520;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var workspace = context.Workspace;
        var now = context.Export.ExportedAt;
        var tailor = context.Character(Aster);
        var courier = context.Character(Ember);
        yield return new(new LedgerEntryId(context.IdFor("ledger-entry", "sample-sale")), new LedgerEntryRecorded(workspace, tailor,
            CashDirection.Income, LedgerCategory.AuctionSale, 45_000, now.AddDays(-1), "Sample sale proceeds"));
        yield return new(new LedgerEntryId(context.IdFor("ledger-entry", "sample-training")), new LedgerEntryRecorded(workspace, courier,
            CashDirection.Expense, LedgerCategory.Training, 12_000, now.AddDays(-2), "Sample training fee"));
    }
}
