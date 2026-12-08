using Cratis.Arc.Chronicle.Testing.Commands;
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
using ForeverAtlas.Workspaces.Changes.UndoingGroup;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_UndoChanges.given;

/// <summary>
/// A workspace with two sources that each contribute one change on the workspace stream: one in the stream lane
/// (<see cref="StreamLaneChange"/>) and one in the workspace lane (<see cref="WorkspaceLaneChange"/>, the newer).
/// Each undo writes a Leveling target of a character of its own; the workspace-lane source can be made to refuse.
/// </summary>
public class a_stream_lane_and_a_workspace_lane_source : Specification
{
    protected const long StreamLaneChange = 100;
    protected const long WorkspaceLaneChange = 101;

    protected readonly CommandScenario<UndoChanges> scenario = new();
    protected readonly WorkspaceId workspace = WorkspaceId.New();
    protected UndoChanges command = null!;
    protected LevelingTargetSet streamLaneCompensation = null!;
    protected LevelingTargetSet workspaceLaneCompensation = null!;

    protected virtual bool WorkspaceLaneRefuses => false;

    void Establish()
    {
        var character = CharacterId.New();
        streamLaneCompensation = new(workspace, new(CharacterId.New(), 20, "2031-06-01"));
        workspaceLaneCompensation = new(workspace, new(CharacterId.New(), 30, "2031-06-01"));
        scenario.Clock(DateTimeOffset.UnixEpoch);
        scenario.Services.AddSingleton<IInstancesOf<IRecentChangeSource>>(new KnownInstancesOf<IRecentChangeSource>(
            new LaneSource("specs.stream", RecentChangeLane.Stream, workspace, StreamLaneChange, streamLaneCompensation, false),
            new LaneSource("specs.workspace", RecentChangeLane.Workspace, workspace, WorkspaceLaneChange, workspaceLaneCompensation, WorkspaceLaneRefuses)));
        var batch = ImportBatchId.For(workspace, "initial");
        scenario.Given.ForEventSource(workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new WorkspaceImportIndexed(batch, [character.Value]));
        scenario.Given.ForEventSource(character).Events(new CharacterObserved(
            workspace, batch, "account", "alt", "Alt", null, null, 12, null, "eu", "forever", DateTimeOffset.UnixEpoch, false));
        command = new(workspace, [StreamLaneChange, WorkspaceLaneChange], [workspace.Value]);
    }

    async Task Destroy() => await scenario.DisposeAsync();

    /// <summary>A source with one change on the workspace stream, in the lane it is given. The change itself does not say its lane.</summary>
    protected sealed class LaneSource(string name, RecentChangeLane lane, WorkspaceId workspace, long changeId, object compensation, bool refuses)
        : IRecentChangeSource, IRecentChangeUndo
    {
        public string Name => name;

        public RecentChangeLane Lane => lane;

        public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind>();

        public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspaceId, IReadModels models) =>
            throw new NotSupportedException();

        public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) => Task.FromResult<IRecentChangeUndo?>(this);

        public Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams) =>
            Task.FromResult<IEnumerable<ContributedChange>>(
            [
                new(new(workspace.Value), changeId, DateTimeOffset.UnixEpoch, "specs.change", null, null, null, false, null, _ => UndoAvailability.Available, Workspace: workspace)
            ]);

        public Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now) =>
            Task.FromResult<(IEnumerable<EventForEventSourceId>, RecentChangeRefusal?)>(refuses
                ? ([], new RecentChangeRefusal("The source refuses.", "specs.refused"))
                : ([new EventForEventSourceId(workspace.Value.ToString(), compensation)], null));

        public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
        {
        }
    }
}
