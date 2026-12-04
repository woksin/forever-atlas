using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;


namespace ForeverAtlas.Specs.Characters.Roster.Detail.when_an_older_export_arrives;

public class when_an_older_export_arrives : Specification
{
    readonly ReadModelScenario<CharacterDetail> _scenario = new();
    readonly DateTimeOffset _newer = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    CharacterDetail _detail = null!;

    void Establish()
    {
        var latestBatch = ImportBatchId.New();
        var olderBatch = ImportBatchId.New();
        var older = _newer.AddHours(-1);
        var latest = new CharacterObserved(_workspace, latestBatch, "fixture-account", "fixture-key", "Fixture Mage", "Mage", null,
            35, null, GameRegion.Unknown, GameRuleset.Unknown, _newer, false);
        _scenario.Given.ForEventSource(_character).Events(
            latest,
            new EquipmentObserved(latestBatch, SectionCompleteness.Complete, _newer, [new(1, 1234)]),
            new InventorySectionObserved(latestBatch, InventoryContainer.Bank, SectionCompleteness.Unknown, null, []),
            latest with { ImportBatchId = olderBatch, ObservedAt = older, Level = 34 },
            new EquipmentObserved(olderBatch, SectionCompleteness.Complete, older, [new(1, 5678)]),
            new InventorySectionObserved(olderBatch, InventoryContainer.Bank, SectionCompleteness.Complete, older, []));
    }

    void Because() => _detail = _scenario.InstanceForEventSourceId(_character)!;

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_keep_the_newer_equipment() => _detail.Equipment!.Slots.Single().ItemId.ShouldEqual(1234);

    [Fact]
    public void should_keep_the_newer_identity() => _detail.Level.ShouldEqual(35);

    [Fact]
    public void should_accept_the_first_known_bank() => _detail.Bank!.Completeness.ShouldEqual(SectionCompleteness.Complete);

    [Fact]
    public void should_show_the_bank_as_known_empty() => _detail.Bank!.Items!.Any().ShouldBeFalse();
}
