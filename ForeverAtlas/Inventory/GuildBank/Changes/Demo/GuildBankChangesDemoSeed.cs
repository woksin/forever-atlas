using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Inventory.GuildBank.Changes.Demo;

public sealed class GuildBankChangesDemoSeed : IDemoSeed
{
    public int Position => 170;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context)
    {
        var character = context.Character(DemoAccountFixture.Aster);
        var earlierBatch = ImportBatchId.For(context.Workspace, "demo:guild-bank:earlier");
        return Task.FromResult<IEnumerable<EventForEventSourceId>>(
        [
            new(character, Reading(context.Workspace, earlierBatch, context.Now.AddDays(-6),
                [new(1, SilkCloth, 12), new(2, BoltOfMageweave, 2)])),
            new(character, Reading(context.Workspace, context.Batch, context.Now.AddHours(-2),
                [new(1, SilkCloth, 20), new(3, DemoObservations.HealingTonic, 4)]))
        ]);
    }

    static GuildBankTabsObserved Reading(WorkspaceId workspace, ImportBatchId batch, DateTimeOffset at, GuildBankStack[] stacks) =>
        new(workspace, batch, new(ExportedGuildBank.CurrentVersion, SectionCompleteness.Partial, at,
            "Sample Archivists", [new(1, "Materials", at, stacks)]));
}
