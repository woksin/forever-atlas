using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.ReadModels;
using Cratis.Types;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_UndoChange;

/// <summary>
/// A change of the workspace lane is named without a stream, as a legacy workspace change is. Its source writes the
/// earlier state back and the undo is marked on the workspace stream with the legacy marker.
/// </summary>
public class when_undoing_a_change_of_the_workspace_lane : Specification
{
    const long SourceChange = 100;
    readonly CommandScenario<UndoChange> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    LevelingTargetSet _compensation = null!;
    CommandResult _result = null!;

    void Establish()
    {
        var character = CharacterId.New();
        _compensation = new(_workspace, new(character, 14, "2031-06-01"));
        _scenario.Services.AddSingleton(TimeProvider.System);
        _scenario.Services.AddSingleton<IInstancesOf<IRecentChangeSource>>(
            new KnownInstancesOf<IRecentChangeSource>(new WorkspaceLaneSource(_workspace, _compensation)));
        var batch = ImportBatchId.For(_workspace, "initial");
        _scenario.Given.ForEventSource(_workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new WorkspaceImportIndexed(batch, [character.Value]));
        _scenario.Given.ForEventSource(character).Events(new CharacterObserved(
            _workspace, batch, "account", "alt", "Alt", null, null, 12, null, "eu", "forever", DateTimeOffset.UtcNow, false));
    }

    async Task Because() => _result = await _scenario.Execute(new UndoChange(_workspace, SourceChange));

    async Task Destroy() => await _scenario.DisposeAsync();

    [Fact]
    public void should_undo_it() => _result.ShouldBeSuccessful();

    [Fact]
    public Task should_append_the_compensation_and_then_the_legacy_marker() =>
        _scenario.ShouldHaveAppendedEventsInOrder(_compensation, new ChangeUndone(SourceChange));

    sealed class WorkspaceLaneSource(WorkspaceId workspace, object compensation) : IRecentChangeSource, IRecentChangeUndo
    {
        public string Name => "specs.workspace";

        public RecentChangeLane Lane => RecentChangeLane.Workspace;

        public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind>();

        public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspaceId, IReadModels models) =>
            throw new NotSupportedException();

        public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) => Task.FromResult<IRecentChangeUndo?>(this);

        public Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams) =>
            Task.FromResult<IEnumerable<ContributedChange>>(
            [
                new(new(workspace.Value), SourceChange, DateTimeOffset.UtcNow, "specs.change", null, null, null, false, null, _ => UndoAvailability.Available)
            ]);

        public Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now) =>
            Task.FromResult<(IEnumerable<EventForEventSourceId>, RecentChangeRefusal?)>(
                ([new EventForEventSourceId(workspace.Value.ToString(), compensation)], null));

        public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
        {
        }
    }
}
