using System.Reactive.Linq;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle.ReadModels;
using Cratis.Types;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.History;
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
/// A source that offers no undo plan still has its changes in the list's newest ten of a stream. Ten newer display-only
/// rows therefore push the older leveling target change out, and undoing that row by id is refused as no longer listed.
/// </summary>
public class when_newer_display_only_rows_push_a_retained_change_out : Specification
{
    const long TargetChange = 3;
    readonly CommandScenario<UndoChange> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    CommandResult _result = null!;

    void Establish()
    {
        var character = CharacterId.New();
        _scenario.Clock(DateTimeOffset.UnixEpoch);
        _scenario.Services.AddSingleton<IInstancesOf<IRecentChangeSource>>(
            new KnownInstancesOf<IRecentChangeSource>(new DisplayOnlySource(), new LevelingTargetChangeSource()));
        var batch = ImportBatchId.For(_workspace, "initial");
        _scenario.Given.ForEventSource(_workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new WorkspaceImportIndexed(batch, [character.Value]));
        _scenario.Given.ForEventSource(character).Events(new CharacterObserved(
            _workspace, batch, "account", "alt", "Alt", null, null, 12, null, "eu", "forever", DateTimeOffset.UnixEpoch, false));
        _scenario.Given.ForEventSource(_workspace).Events(new LevelingTargetSet(_workspace, new(character, 14, "2031-06-01")));
    }

    async Task Because() => _result = await _scenario.Execute(new UndoChange(_workspace, TargetChange, _workspace.Value));

    async Task Destroy() => await _scenario.DisposeAsync();

    [Fact]
    public void should_refuse_to_undo_the_evicted_change() => _result.ShouldHaveValidationErrors();

    [Fact]
    public Task should_append_nothing() => _scenario.ShouldNotHaveAppendedEvents();

    sealed class DisplayOnlySource : IRecentChangeSource
    {
        public string Name => "display-only";

        public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind>();

        public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspaceId, IReadModels models) =>
            models.Observe<LevelingTargetHistory>(history => history.Id == workspaceId)
                .Select(histories => histories.SelectMany(_ => Rows(workspaceId)));

        public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) => Task.FromResult<IRecentChangeUndo?>(null);

        public async Task<IEnumerable<ContributedChange>> ReadDisplayOnlyChanges(RecentChangeUndoContext context, IReadOnlyCollection<ChangeStreamId> streams)
        {
            var workspace = context.WorkspaceId;
            if (!streams.Contains(new ChangeStreamId(workspace.Value))) return [];
            var snapshot = await context.ReadProtected<LevelingTargetHistory>(workspace.Value, new ReadUndoLevelingHistory(workspace));
            return snapshot is null ? [] : Rows(workspace);
        }

        static IEnumerable<ContributedChange> Rows(WorkspaceId workspace) =>
            Enumerable.Range(100, 10).Select(id => new ContributedChange(
                new(workspace.Value), id, DateTimeOffset.UnixEpoch, "specs.display", null, null, null, false, null,
                _ => UndoAvailability.NotSupported, Workspace: workspace));
    }
}
