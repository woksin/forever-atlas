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
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.BulkEditing.History;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.UndoingGroup;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Workspaces.Changes.BulkEditing.History.for_UndoChanges.given;

/// <summary>
/// A workspace with a recorded bulk edit of two changes, both contributed to the workspace journal by a source of the
/// specification. The marker is served by the seam's own source from the stored <see cref="BulkEditRecorded"/>.
/// Each member's undo writes a Leveling target of a character of its own; the older member can be made to refuse.
/// </summary>
public class a_recorded_bulk_edit_of_two_contributed_changes : Specification
{
    protected const long Marker = 1;
    protected const long OlderMember = 100;
    protected const long NewerMember = 101;

    protected readonly CommandScenario<UndoChanges> scenario = new();
    protected readonly WorkspaceId workspace = WorkspaceId.New();
    protected LevelingTargetSet olderCompensation = null!;
    protected LevelingTargetSet newerCompensation = null!;

    protected virtual bool OlderMemberRefuses => false;

    protected virtual bool AlreadyUndone => false;

    void Establish()
    {
        var group = Guid.NewGuid();
        olderCompensation = new(workspace, new(CharacterId.New(), 20, "2031-06-01"));
        newerCompensation = new(workspace, new(CharacterId.New(), 30, "2031-06-01"));
        scenario.Clock(DateTimeOffset.UnixEpoch);
        scenario.Services.AddSingleton<IInstancesOf<IRecentChangeSource>>(new KnownInstancesOf<IRecentChangeSource>(
            new BulkEditChangeSource(),
            new MemberSource(workspace, group, new() { [OlderMember] = olderCompensation, [NewerMember] = newerCompensation }, OlderMemberRefuses ? OlderMember : null)));

        // The events occupy sequence numbers 0 and 1 of the workspace stream, and 2 when the bulk edit was undone.
        object[] history = [new WorkspaceCreated(new("Personal"), false), new BulkEditRecorded(group, 2, [])];
        scenario.Given.ForEventSource(workspace).Events(AlreadyUndone ? [.. history, new BulkEditUndone(Marker)] : history);
    }

    async Task Destroy() => await scenario.DisposeAsync();

    /// <summary>A workspace-lane source whose changes are the members of one bulk edit.</summary>
    protected sealed class MemberSource(WorkspaceId workspace, Guid group, Dictionary<long, object> compensations, long? refused)
        : IRecentChangeSource, IRecentChangeUndo
    {
        public string Name => "specs.members";

        public RecentChangeLane Lane => RecentChangeLane.Workspace;

        public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind>();

        public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspaceId, IReadModels models) =>
            throw new NotSupportedException();

        public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) => Task.FromResult<IRecentChangeUndo?>(this);

        public Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams) =>
            Task.FromResult<IEnumerable<ContributedChange>>(
            [
                .. compensations.Keys.Select(id => new ContributedChange(
                    new(workspace.Value), id, DateTimeOffset.UnixEpoch, "specs.member", null, null, null, false, null,
                    _ => UndoAvailability.Available, BulkGroupId: group, Workspace: workspace))
            ]);

        public Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now) =>
            Task.FromResult<(IEnumerable<EventForEventSourceId>, RecentChangeRefusal?)>(changeId == refused
                ? ([], new RecentChangeRefusal("The source refuses.", "specs.refused"))
                : ([new EventForEventSourceId(workspace.Value.ToString(), compensations[changeId])], null));

        public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
        {
        }
    }
}
