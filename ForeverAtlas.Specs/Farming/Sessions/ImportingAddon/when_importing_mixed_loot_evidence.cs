using ForeverAtlas.Farming.Sessions.ImportingAddon;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.RecordingGold;
using ForeverAtlas.Farming.Sessions.RecordingLoot;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Farming.Sessions.ImportingAddon;

public class when_importing_mixed_loot_evidence : Specification
{
    const string Export = """
        ForeverAtlasDB = {
            schema = 1, addonVersion = "0.2", accountToken = "fixture-account", deviceId = "fixture-device",
            exportGeneration = 1, gameBuild = "Classic", exportedAt = 1764849300,
            characters = { example = { name = "Example", observedAt = 1764849300, sections = {} } },
            sessions = { { id = "session-one", characterKey = "example", startedAt = 1764849000,
                endedAt = 1764849300, elapsedSeconds = 300, rawCopper = 6,
                loot = { { itemId = 123, quantity = 1 }, { itemId = 123, quantity = 2, sourceKind = "ore" },
                         { itemId = 123, quantity = 3, sourceKind = "future-kind" } },
                lootCapture = { partial = true, unverified = true },
                coinMovements = { version = 1, partial = false, rows = {
                    { kind = "loot", inCopper = 2, outCopper = 0, lootSources = { { sourceKind = "ore", inCopper = 2 } } },
                    { kind = "mailbox", inCopper = 4, outCopper = 0 }
                } }
            } }
        }
        """;

    readonly WorkspaceId _workspace = WorkspaceId.New();
    object[] _facts = [];

    void Because()
    {
        AddonSessionFile.Parse(_workspace, Export).TryGetResult(out var file).ShouldBeTrue();
        var report = file!.Sessions.Single();
        var command = new ImportAddonFarmSession(_workspace, report.IdIn(_workspace), Export);
        _facts = [.. command.Handle(null, report).Select(entry => entry.Event)];
    }

    [Fact]
    public void should_preserve_confirmed_quantities_without_promoting_legacy_bag_gains() =>
        _facts.OfType<FarmLootRecorded>().Select(row => (row.SourceKind, row.Quantity)).ToArray()
            .ShouldEqual([(null, 1), ("ore", 2), ("unknown", 3)]);

    [Fact]
    public void should_attribute_only_loot_coin_without_recording_cash()
    {
        var rows = _facts.OfType<FarmSessionCoinMovementObserved>().Single().Movement.Rows;
        rows.Single(row => row.Kind == CoinWindowKind.Loot).LootSources!.Single().ShouldEqual(new LootCoinTotal("ore", 2));
        rows.Single(row => row.Kind == CoinWindowKind.Mailbox).LootSources.ShouldBeNull();
        _facts.OfType<FarmRawGoldRecorded>().ShouldBeEmpty();
    }
}
