using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Accounts.Import.AllTheThings;
using ForeverAtlas.Accounts.Import.AllTheThings.Importing;
using ForeverAtlas.Collections.Observations.AllTheThings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Collections.Observations.AllTheThings.for_AttCollectionObservation;

public class when_replaying_collection_snapshots : Specification
{
    readonly ReadModelScenario<AttCollectionObservation> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly AttAccountId _account = new(Guid.NewGuid());
    readonly AttAccountId _removedAccount = new(Guid.NewGuid());
    AttCollectionObservation _latest = null!;
    AttCollectionObservation? _removed;

    async Task Because()
    {
        await _scenario.ProcessAppendedEvents([
            Appended(_account, Observed(101), 0),
            Appended(_removedAccount, Observed(200), 1),
            Appended(_account, Observed(102), 2),
            Appended(_removedAccount, new WorkspaceItemRemoved(), 3)
        ]);
        _latest = _scenario.InstanceForEventSourceId(_account)!;
        _removed = _scenario.InstanceForEventSourceId(_removedAccount);
    }

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_use_the_latest_snapshot_without_unioning_it_with_earlier_ids() =>
        _latest.AccountCategories.Single().CollectedIds.ShouldEqual(new[] { 102 });

    [Fact]
    public void should_show_when_atlas_observed_the_latest_snapshot() =>
        _latest.ImportedAt.ShouldEqual(DateTimeOffset.UnixEpoch.AddMinutes(2));

    [Fact]
    public void should_not_show_a_removed_account() => _removed.ShouldBeNull();

    AttCollectionObserved Observed(int id) => new(_workspace, new("Fixture"), new("AllTheThings"), new("fixture revision"),
        [new("Quests", [id], null)], []);

    static AppendedEvent Appended(AttAccountId account, object fact, ulong sequence) => new(EventContext.EmptyWithEventSourceId(account) with
    {
        EventType = Defaults.Instance.EventTypes.GetEventTypeFor(fact.GetType()),
        SequenceNumber = sequence,
        Occurred = DateTimeOffset.UnixEpoch.AddMinutes(sequence)
    }, fact);
}
