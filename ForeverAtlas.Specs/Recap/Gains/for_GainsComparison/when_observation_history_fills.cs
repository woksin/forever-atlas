using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Recap.Gains;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Recap.Gains.for_GainsComparison;

public class when_observation_history_fills : Specification
{
    static readonly DateTimeOffset _first = new(2031, 6, 1, 12, 0, 0, TimeSpan.Zero);
    readonly ReadModelScenario<ProfessionObservationHistory> _professions = new();
    readonly ReadModelScenario<CollectionObservationHistory> _collections = new();
    readonly CharacterId _character = CharacterId.New();
    ObservedChange _skill = null!;
    ObservedChange _mounts = null!;

    void Establish()
    {
        var batch = ImportBatchId.New();
        var character = new CharacterObserved(WorkspaceId.New(), batch, "fixture", "fixture-key", "Fixture Mage", null, null, null, null,
            "eu", "forever", _first, false);
        // Deliver oldest last and then repeat the newest observation. Neither should evict a retained date.
        int[] offsets = [.. Enumerable.Range(1, 64), 0, 64];
        var professionEvents = offsets.Select(day => new ProfessionsObserved(batch, SectionCompleteness.Partial, _first.AddDays(day), [new("alchemy", day, 300, [])]));
        var mountEvents = offsets.Select(day => new MountJournalObserved(batch, new(SectionCompleteness.Partial, _first.AddDays(day), [.. Enumerable.Range(1, day + 1)])));
        _professions.Given.ForEventSource(_character).Events([character, .. professionEvents]);
        _collections.Given.ForEventSource(_character).Events([character, .. mountEvents]);
    }

    void Because()
    {
        _skill = GainsComparison.CompareProfessions([_professions.InstanceForEventSourceId(_character)!], _first, _first.AddDays(1)).Single().Skill;
        _mounts = GainsComparison.CompareCollections([_collections.InstanceForEventSourceId(_character)!], _first, _first.AddDays(1)).Single().Count;
    }

    void Destroy()
    {
        _professions.Dispose();
        _collections.Dispose();
    }

    [Fact]
    void should_leave_the_oldest_date_unobserved_without_losing_the_next_date_on_replay() =>
        (_skill, _mounts).ShouldEqual((new ObservedChange(null, null, _first.AddDays(1), 1, null),
            new ObservedChange(null, null, _first.AddDays(1), 2, null)));
}
