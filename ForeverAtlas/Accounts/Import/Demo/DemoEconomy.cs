using ForeverAtlas.Farming.DropAttempts;
using ForeverAtlas.Farming.DropAttempts.Defining;
using ForeverAtlas.Farming.LootLog;
using ForeverAtlas.Farming.LootLog.Listing;
using ForeverAtlas.Farming.Sessions.Sampling;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries.Recording;
using ForeverAtlas.Professions.Cooldowns.Record;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Accounts.Import.Demo;

internal static class DemoEconomy
{
    internal static IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace, AccountExport export)
    {
        var now = export.ExportedAt;
        var tailor = CharacterId.For(workspace, Alias, Aster);
        var courier = CharacterId.For(workspace, Alias, Ember);
        var batch = ImportBatchId.For(workspace, export.BatchId);
        foreach (var (days, tailorCopper, courierCopper) in new (int, long, long)[]
        {
            (18, 895_500, 30_050), (10, 1_110_600, 17_250), (3, 1_216_000, 12_000)
        })
        {
            var at = now.AddDays(-days);
            // Historical readings on the same demo import; the latest observations remain unchanged.
            yield return new(tailor, new CurrencyObserved(batch, SectionCompleteness.Complete, at, new Copper(tailorCopper), Source: export.Source.Id.Value));
            yield return new(courier, new CurrencyObserved(batch, SectionCompleteness.Complete, at, new Copper(courierCopper), Source: export.Source.Id.Value));
        }
        yield return new(tailor, new ProfessionCooldownRecorded(TransmuteCooldown, now.AddMinutes(-30)));
        yield return new(LedgerEntryId.New(), new LedgerEntryRecorded(workspace, tailor,
            CashDirection.Income, LedgerCategory.AuctionSale, 45_000, now.AddDays(-1), "Sample sale proceeds"));
        yield return new(LedgerEntryId.New(), new LedgerEntryRecorded(workspace, courier,
            CashDirection.Expense, LedgerCategory.Training, 12_000, now.AddDays(-2), "Sample training fee"));
        yield return new(DropTargetId.New(), new DropTargetDefined(workspace, 9952012, "Sample observatory lens",
            AttemptBasis.InstanceEntry, DemoObservations.Instance, null, null, null, now.AddDays(-7)));

        foreach (var farmEvent in SampleFarmSessions.Build(workspace, courier, now))
        {
            yield return farmEvent;
        }

        var window = new LootWindowObservation("sample-loot-1", now.AddDays(-1), 9952013, false,
            [new("Creature", 9952014, "Sample Hall Steward", [new(900001, 4), new(900002, 2)])]);
        var id = LootWindowId.For(workspace, window.RecordId);
        var provenance = new LootLogProvenance(ImportBatchId.For(workspace, export.BatchId), export.Source.Id, export.Source.Version, export.Game.Build);
        yield return new(id, new LootWindowObserved(workspace, window, provenance));
        yield return new(workspace, new WorkspaceLootWindowsIndexed([id.Value]));
    }
}
