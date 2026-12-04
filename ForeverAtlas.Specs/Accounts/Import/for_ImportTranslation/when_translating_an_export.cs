using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Accounts.Import.for_ImportTranslation;

public class when_translating_an_export : Specification
{
    readonly WorkspaceId _workspace = new(new Guid("fcd1e883-abd4-42ee-80a0-e2c3b378d347"));
    readonly DateTimeOffset _observedAt = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    AccountExport _export = null!;
    EventForEventSourceId[] _events = [];

    void Establish() => _export = new(
        1, "export:one", "fixture-device", "fixture-account", new("test", "1", 1),
        new("Forever", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), _observedAt,
        [new("same-source-key", "Fixture Priest", "Priest", null, 12, null, _observedAt,
            new(Bank: new(SectionCompleteness.Unknown, null, null)))]);

    void Because() => _events = ImportTranslation.Translate(_workspace, _export, isDemo: false).ToArray();

    [Fact]
    public void should_record_only_the_present_bank_section() => _events.Skip(2).Select(entry => entry.Event)
        .Single().ShouldBeOfExactType<InventorySectionObserved>();

    [Fact]
    public void should_record_unknown_bank() => _events.Select(entry => entry.Event).OfType<InventorySectionObserved>()
        .Select(section => (section.Container, section.Completeness)).Single()
        .ShouldEqual((InventoryContainer.Bank, SectionCompleteness.Unknown));

    [Fact]
    public void should_not_record_absent_sections() => _events.Length.ShouldEqual(3);

    [Fact]
    public void should_preserve_unknown_region() => ((CharacterObserved)_events[1].Event).Region.ShouldEqual(GameRegion.Unknown);

    [Fact]
    public void should_keep_faction_unobserved() => ((CharacterObserved)_events[1].Event).Faction.ShouldBeNull();

    [Fact]
    public void should_keep_character_identity_stable_across_imports() => _events[1].EventSourceId.ShouldEqual(
        ImportTranslation.Translate(_workspace, _export with { BatchId = "export:two" }, false).ElementAt(1).EventSourceId);

    [Fact]
    public void should_separate_same_source_key_under_two_accounts() => _events[1].EventSourceId.Equals(
        ImportTranslation.Translate(_workspace, _export with { AccountAlias = "other-account" }, false).ElementAt(1).EventSourceId)
        .ShouldBeFalse();
}
