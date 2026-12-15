using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Professions.Matrix.SkillLines;
using ForeverAtlas.Recap.Gains;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Recap.Gains.for_GainsComparison;

public class when_comparing_dated_skill_and_collection_observations : Specification
{
    static readonly DateTimeOffset _first = new(2031, 6, 1, 12, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset _last = _first.AddDays(7);
    readonly ReadModelScenario<ProfessionObservationHistory> _professions = new();
    readonly ReadModelScenario<CollectionObservationHistory> _collections = new();
    readonly CharacterId _character = CharacterId.New();
    readonly CharacterId _itemRemoved = CharacterId.New();
    readonly CharacterId _workspaceRemoved = CharacterId.New();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly ImportBatchId _batch = ImportBatchId.New();
    CharacterGains _gains = null!;
    bool _removedHistoryRemains;

    async Task Establish()
    {
        MountJournalObserved earlierMounts = new(_batch, new(SectionCompleteness.Partial, _first, [1]));
        ProfessionSkillLinesObserved earlierSkills = new(_batch, new(1, SectionCompleteness.Partial, _first, [new("Alchemy", "Professions", 0, 300)]));
        var lastCollections = new CharacterCollectionsObserved(_batch,
            new(SectionCompleteness.Partial, _last, [101, 102]),
            new(SectionCompleteness.Partial, _first, [201]),
            new(SectionCompleteness.Partial, _last, [301]));

        await _professions.ProcessAppendedEvents([
            Appended(_character, Character(), 0),
            Appended(_character, new ProfessionsObserved(_batch, SectionCompleteness.Partial, _last,
                [new("legacy:Alchemy", 25, 300, []), new("legacy:Cooking", 15, 300, [])]), 1),
            Appended(_character, earlierSkills, 2),
            Appended(_character, earlierSkills, 3),
            Appended(_character, new ProfessionSkillLinesObserved(_batch, new(1, SectionCompleteness.Partial, _last.AddDays(1),
                [new("Alchemy", "Professions", 50, 300)])), 4),
            .. RemovedEvents(earlierSkills)
        ]);
        await _collections.ProcessAppendedEvents([
            Appended(_character, Character(), 0),
            Appended(_character, new MountJournalObserved(_batch, new(SectionCompleteness.Partial, _last, [1, 2, 3])), 1),
            Appended(_character, earlierMounts, 2),
            Appended(_character, earlierMounts, 3),
            Appended(_character, lastCollections, 4),
            Appended(_character, lastCollections, 5),
            .. RemovedEvents(earlierMounts)
        ]);
    }

    void Because()
    {
        var roster = CharacterDetail.Reduce(Character(), null, EventContext.EmptyWithEventSourceId(_character));
        _gains = CharacterGains.Build([roster], [], [], [], [_professions.InstanceForEventSourceId(_character)!],
            [_collections.InstanceForEventSourceId(_character)!], _first, _last).Single();
        _removedHistoryRemains = new[] { _itemRemoved, _workspaceRemoved }.Any(id =>
            _professions.InstanceForEventSourceId(id) is not null || _collections.InstanceForEventSourceId(id) is not null);
    }

    void Destroy()
    {
        _professions.Dispose();
        _collections.Dispose();
    }

    [Fact]
    void should_compare_an_observed_zero_skill_to_the_latest_value_without_counting_replays() =>
        _gains.Professions.Single(row => row.Name == "Alchemy").Skill.ShouldEqual(new ObservedChange(_first, 0, _last, 25, 25));

    [Fact]
    void should_not_infer_zero_skill_before_the_first_observation() =>
        _gains.Professions.Single(row => row.Name == "Cooking").Skill.ShouldEqual(new ObservedChange(null, null, _last, 15, null));

    [Fact]
    void should_compare_reported_counts_by_kind_and_use_each_kinds_own_observation_time() =>
        _gains.Collections.Select(row => (row.Kind, row.Count)).ShouldEqual(
        [
            (ObservedCollectionKind.Mounts, new ObservedChange(_first, 1, _last, 3, 2)),
            (ObservedCollectionKind.Companions, new ObservedChange(null, null, _last, 2, null)),
            (ObservedCollectionKind.Titles, new ObservedChange(_first, 1, _first, 1, 0)),
            (ObservedCollectionKind.Toys, new ObservedChange(null, null, _last, 1, null))
        ]);

    [Fact]
    void should_not_keep_observations_for_a_removed_character() =>
        _removedHistoryRemains.ShouldBeFalse();

    CharacterObserved Character() => new(_workspace, _batch, "fixture", "fixture-key", "Fixture Mage", null, null, null, null, "eu", "forever", _first, false);

    AppendedEvent[] RemovedEvents(object observation) =>
    [
        Appended(_itemRemoved, Character(), 6),
        Appended(_itemRemoved, observation, 7),
        Appended(_itemRemoved, new WorkspaceItemRemoved(), 8),
        Appended(_workspaceRemoved, Character(), 9),
        Appended(_workspaceRemoved, observation, 10),
        Appended(_workspaceRemoved, new CharacterRemovedWithWorkspace(), 11)
    ];

    static AppendedEvent Appended(CharacterId id, object fact, ulong sequence) => new(EventContext.EmptyWithEventSourceId(id) with
    {
        EventType = Defaults.Instance.EventTypes.GetEventTypeFor(fact.GetType()),
        SequenceNumber = sequence
    }, fact);
}
