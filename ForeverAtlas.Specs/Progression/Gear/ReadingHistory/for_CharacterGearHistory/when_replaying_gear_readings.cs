using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.ReadingHistory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Progression.Gear.ReadingHistory.for_CharacterGearHistory;

public class when_replaying_gear_readings
{
    static readonly DateTimeOffset _start = new(2030, 3, 14, 12, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    readonly ImportBatchId _batch = ImportBatchId.New();

    [Theory]
    [InlineData(SectionCompleteness.Complete, 1)]
    [InlineData(SectionCompleteness.Partial, 2)]
    public async Task should_require_a_complete_change_for_a_new_version(SectionCompleteness completeness, int item)
    {
        var row = await Replay(Character(0, 32), Gear(0, 1), Gear(1, item, completeness));

        var version = row!.Versions.Single();
        version.ObservedAt.ShouldEqual(_start);
        version.Level.ShouldEqual(32);
        version.Slots.Single().ItemId.Value.ShouldEqual(1);
    }

    [Fact]
    public async Task should_retain_the_latest_fifty_versions_even_after_an_older_import()
    {
        var readings = Enumerable.Range(0, 51).Select(index => Gear(index, index + 1));
        var row = await Replay([Character(0, 32), .. readings, Gear(-1, 999)]);

        row!.Versions.Select(version => version.Slots.Single().ItemId.Value).ShouldEqual(Enumerable.Range(2, 50));
    }

    [Fact]
    public async Task should_not_invent_a_swap_before_an_unchanged_newer_reading()
    {
        var row = await Replay(Character(0, 32), Gear(0, 1), Gear(3, 1), Character(2, 35), Gear(2, 2), Gear(4, 3));

        row!.Versions.Select(version => version.Slots.Single().ItemId.Value).ShouldEqual([1, 3]);
    }

    [Theory]
    [InlineData(0, true, 32)]
    [InlineData(20, true, 32)]
    [InlineData(-1, true, null)]
    [InlineData(20, false, null)]
    public async Task should_show_the_level_last_read_before_the_gear_in_the_same_import(int gearMinute, bool sameImport, int? level)
    {
        var gear = Gear(gearMinute, 1);
        var row = await Replay(Character(0, 32), sameImport ? gear : gear with { ImportBatchId = ImportBatchId.New() });

        row!.Versions.Single().Level.ShouldEqual(level);
    }

    [Fact]
    public async Task should_clear_history_when_the_character_is_removed_with_the_workspace() =>
        (await Replay(Character(0, 32), Gear(0, 1), new CharacterRemovedWithWorkspace())).ShouldBeNull();

    CharacterObserved Character(int minute, int level) => new(_workspace, _batch, new("fixture-account"), new("fixture-character"),
        "Character", null, null, level, null, GameRegion.Unknown, GameRuleset.Unknown, _start.AddMinutes(minute), false);

    EquipmentObserved Gear(int minute, int item, SectionCompleteness completeness = SectionCompleteness.Complete) =>
        new(_batch, completeness, _start.AddMinutes(minute), [new(16, item)]);

    async Task<CharacterGearHistory?> Replay(params object[] facts)
    {
        using var scenario = new ReadModelScenario<CharacterGearHistory>();
        await scenario.ProcessAppendedEvents(facts.Select((fact, index) => new AppendedEvent(EventContext.EmptyWithEventSourceId(_character) with
        {
            EventType = Defaults.Instance.EventTypes.GetEventTypeFor(fact.GetType()),
            SequenceNumber = (ulong)index,
            Occurred = _start.AddSeconds(index)
        }, fact)).ToArray());
        return scenario.InstanceForEventSourceId(_character);
    }
}
