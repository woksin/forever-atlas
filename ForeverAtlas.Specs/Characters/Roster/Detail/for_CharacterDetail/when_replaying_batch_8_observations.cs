using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Pets.Roster;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Instances.Recaps;
using ForeverAtlas.Progression.Sightings.Observing;
using ForeverAtlas.Workshop.Enchanting.Yields;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Characters.Roster.Detail.for_CharacterDetail;

public class when_replaying_batch_8_observations : Specification
{
    static readonly DateTimeOffset _entry = DateTimeOffset.FromUnixTimeSeconds(1764849200);
    static readonly DateTimeOffset _exit = _entry.AddMinutes(1);
    readonly ReadModelScenario<CharacterDetail> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly ImportBatchId _batch = ImportBatchId.New();
    readonly AccountAlias _account = new("fixture-account");
    readonly SourceCharacterKey _keptKey = new("fixture-kept");
    readonly SourceCharacterKey _removedKey = new("fixture-removed");
    CharacterDetail _kept = null!;
    CharacterDetail? _removed;

    async Task Because()
    {
        var kept = CharacterId.For(_workspace, _account, _keptKey);
        var removed = CharacterId.For(_workspace, _account, _removedKey);
        var closed = new InstanceRecapsObserved(_batch, new(1, _exit, [new("run:1", null, _entry, _exit, 25, [], [])]));
        var receipt = new DisenchantYieldsObserved(_batch, new(1, _exit, [new("receipt:1", 303, _exit, [new(505, 2)])]));
        await _scenario.ProcessAppendedEvents([
            Appended(kept, Character(_keptKey), 0),
            Appended(removed, Character(_removedKey), 1),
            Appended(kept, closed, 2),
            Appended(kept, new InstanceRecapsObserved(_batch, new(1, _entry, [new("run:1", null, _entry, null, null, [], [])])), 3),
            Appended(kept, new RareSightingsObserved(_batch, new(1, _exit, [new("NPC", "rare", "Zone", _exit)])), 4),
            Appended(kept, new RareSightingsObserved(_batch, new(1, _entry, [new("NPC", "rare", "Zone", _entry)])), 5),
            Appended(kept, new HunterPetsObserved(_batch, new(1, _exit, null, new(_exit, []))), 6),
            Appended(kept, new HunterPetsObserved(_batch, new(1, _entry, new(_entry, new("Pet", "Cat", 20, null, null)), null)), 7),
            Appended(kept, receipt, 8),
            Appended(kept, receipt, 9),
            Appended(removed, closed, 10),
            Appended(removed, new WorkspaceItemRemoved(), 11),
        ]);
        _kept = _scenario.InstanceForEventSourceId(kept)!;
        _removed = _scenario.InstanceForEventSourceId(removed);
    }

    void Destroy() => _scenario.Dispose();

    [Fact] public void should_keep_a_confirmed_exit_over_an_entry_only_reimport() => _kept.InstanceRecaps!.Rows.Single().ExitedAt!.Value.ShouldEqual(_exit);
    [Fact] public void should_keep_the_newest_sighting() => _kept.RareSightings!.Rows.Single().At.ShouldEqual(_exit);
    [Fact] public void should_merge_active_pet_data_independently_of_stable_data() => _kept.HunterPets!.Active!.At.ShouldEqual(_entry);
    [Fact] public void should_keep_the_newer_independent_stable_reading() => _kept.HunterPets!.Stable!.At.ShouldEqual(_exit);
    [Fact] public void should_not_count_the_same_disenchant_twice() => _kept.DisenchantYields!.Rows.Length.ShouldEqual(1);
    [Fact] public void should_remove_observations_with_the_character() => _removed.ShouldBeNull();

    CharacterObserved Character(SourceCharacterKey key) => new(_workspace, _batch, _account, key,
        "Hunter", "Hunter", null, 20, null, GameRegion.Unknown, GameRuleset.Unknown, _entry, false);

    static AppendedEvent Appended(CharacterId id, object fact, ulong sequence) => new(EventContext.EmptyWithEventSourceId(id) with
    {
        EventType = Defaults.Instance.EventTypes.GetEventTypeFor(fact.GetType()),
        SequenceNumber = sequence,
        Occurred = _entry.AddSeconds(sequence)
    }, fact);
}
