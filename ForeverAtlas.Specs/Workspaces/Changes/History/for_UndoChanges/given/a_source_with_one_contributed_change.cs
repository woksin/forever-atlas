using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.ReadModels;
using Cratis.Types;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Reservations.History;
using ForeverAtlas.Inventory.Reservations.Reserve;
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
/// An item reserve change and a change from a second source share the workspace stream. The second source's undo writes
/// a leveling target, or refuses.
/// </summary>
public class a_source_with_one_contributed_change : Specification
{
    protected const long ReserveChange = 3;
    protected const long SourceChange = 4;
    protected const int ReservedItem = 5;

    protected readonly CommandScenario<UndoChanges> scenario = new();
    protected readonly WorkspaceId workspace = WorkspaceId.New();
    protected readonly CharacterId character = CharacterId.New();
    protected UndoChanges command = null!;
    protected ContributingSource source = null!;
    protected StoredLevelingTarget other = null!;

    protected virtual bool Refuses => false;

    void Establish()
    {
        other = new(CharacterId.New(), 20, "2031-06-01");
        source = new(workspace, Refuses, new LevelingTargetSet(workspace, other), SourceChange);
        scenario.Clock(DateTimeOffset.UnixEpoch);
        scenario.Services.AddSingleton<IInstancesOf<IRecentChangeSource>>(
            new KnownInstancesOf<IRecentChangeSource>(source, new ItemReserveChangeSource()));
        var batch = ImportBatchId.For(workspace, "initial");
        scenario.Given.ForEventSource(workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new WorkspaceImportIndexed(batch, [character.Value]));
        scenario.Given.ForEventSource(character).Events(new CharacterObserved(
            workspace, batch, "account", "alt", "Alt", null, null, 12, null, "eu", "forever", DateTimeOffset.UnixEpoch, false));

        // The setup events occupy sequence numbers 0 through 2; the reserve change is the next one.
        scenario.Given.ForEventSource(workspace).Events(new ItemReserveSet(workspace, ReservedItem, 3, "raid"));
        command = new(workspace, [ReserveChange, SourceChange], [workspace.Value]);
    }

    async Task Destroy() => await scenario.DisposeAsync();

    protected sealed class ContributingSource(WorkspaceId workspace, bool refuses, object compensation, long changeId) : IRecentChangeSource, IRecentChangeUndo
    {
        public string Name => "specs";

        public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind>();

        public int Plans { get; private set; }

        public int Applications { get; private set; }

        public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspaceId, IReadModels models) =>
            throw new NotSupportedException();

        public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context)
        {
            Plans++;
            return Task.FromResult<IRecentChangeUndo?>(this);
        }

        public Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams) =>
            Task.FromResult<IEnumerable<ContributedChange>>(
            [
                new(new(workspace.Value), changeId, DateTimeOffset.UnixEpoch, "specs.change", null, null, null, false, null, _ => UndoAvailability.Available, Workspace: workspace)
            ]);

        public Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now) =>
            Task.FromResult<(IEnumerable<EventForEventSourceId>, RecentChangeRefusal?)>(refuses
                ? ([], new RecentChangeRefusal("The source refuses.", "specs.refused"))
                : ([new EventForEventSourceId(workspace.Value.ToString(), compensation)], null));

        public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events) => Applications++;
    }
}
