using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Characters.Roster.Directory.when_currency_is_observed;

public class when_currency_is_observed : Specification
{
    readonly ReadModelScenario<CharacterDirectoryEntry> _scenario = new();
    readonly DateTimeOffset _now = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    readonly CharacterId _zero = CharacterId.New();
    readonly CharacterId _unknown = CharacterId.New();
    CharacterDirectoryEntry _zeroEntry = null!;
    CharacterDirectoryEntry _unknownEntry = null!;

    async Task Establish()
    {
        var batch = ImportBatchId.New();
        var character = new CharacterObserved(WorkspaceId.New(), batch, "fixture-account", "fixture-key", "Fixture Mage",
            null, null, null, null, GameRegion.Unknown, GameRuleset.Unknown, _now, false);
        await _scenario.ProcessAppendedEvents([
            Appended(_zero, character, 0),
            Appended(_zero, new CurrencyObserved(batch, SectionCompleteness.Complete, _now, 0L), 1),
            Appended(_unknown, character, 2),
            Appended(_unknown, new CurrencyObserved(batch, SectionCompleteness.Partial, _now, null), 3)
        ]);
    }

    AppendedEvent Appended(CharacterId id, object fact, ulong sequence) => new(EventContext.EmptyWithEventSourceId(id) with
    {
        EventType = Defaults.Instance.EventTypes.GetEventTypeFor(fact.GetType()),
        SequenceNumber = sequence,
        Occurred = _now
    }, fact);

    void Because()
    {
        _zeroEntry = _scenario.InstanceForEventSourceId(_zero)!;
        _unknownEntry = _scenario.InstanceForEventSourceId(_unknown)!;
    }

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_keep_observed_zero() => _zeroEntry.CurrencyCopper.ShouldEqual(new Copper(0));

    [Fact]
    public void should_not_turn_missing_copper_into_zero() => _unknownEntry.CurrencyCopper.ShouldBeNull();
}
