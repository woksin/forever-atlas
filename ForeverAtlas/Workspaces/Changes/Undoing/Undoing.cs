using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Monads;
using Cratis.Types;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.UndoingGroup;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Changes.Undoing;

/// <summary>
/// Undoes one recent player-entered change (ADR 0179). Nothing is deleted: the slice that owns the change decides the
/// events that write the earlier authored state back, and the command ends them with <see cref="ChangeUndone"/>. It
/// refuses whenever the earlier state cannot be put back exactly; nothing is reconstructed partially.
/// A change recorded on a stream of its own (ADR 0202) is named with <see cref="StreamId"/>, as its row in the
/// Recent changes list gives it; its compensating events and <see cref="StreamChangeUndone"/> go to that stream.
/// </summary>
[Command]
public record UndoChange(WorkspaceId WorkspaceId, long ChangeId, Guid? StreamId = null) : ICanProvideEventSourceId
{
    const string NotListed = "That change is no longer in the recent changes list.";
    const string PartOfBulkEdit = "Undo the whole bulk edit from Recent changes.";

    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(
        WorkspaceContents? workspace, TimeProvider clock, ICommandPipeline pipeline,
        CancellationToken cancellationToken, IInstancesOf<IRecentChangeSource>? sources = null)
    {
        if (workspace is { IsDeleted: true }) return Refuse("Choose an active workspace.", nameof(WorkspaceId));
        var dependencies = new UndoDependencies(pipeline, cancellationToken);
        var plans = RecentChangeUndoPlans.For(sources, WorkspaceId, workspace, dependencies.CharacterAt, dependencies);
        if (StreamId is { } streamId) return await UndoOnStream(streamId, workspace, plans, clock.GetUtcNow());

        // The change is looked up in the workspace journal as the list shows it: the entries the sources contribute in
        // the workspace lane, under the one shared cap.
        var owned = await plans.OnWorkspace();
        var retained = RecentChangeWindow.WorkspaceJournal(WorkspaceId, owned.Select(entry => entry.Change));
        if (retained.FirstOrDefault(entry => entry.Id == ChangeId) is not { } member) return Refuse(NotListed);
        if (member.BulkGroupId is not null) return Refuse(PartOfBulkEdit);

        // The marker of a bulk edit stands for its members: the group undo resolves them from the list.
        if (member.Marker is { } bulk)
            return await new UndoChanges(WorkspaceId, [], bulk.Group.StreamIds).DecideGroup(workspace, dependencies, clock, bulk, sources);

        return await Undo(owned, member.Contributed, member.Superseded, clock.GetUtcNow());
    }

    // The change is looked up in the same window the list shows: a change the window has trimmed is gone.
    async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> UndoOnStream(
        Guid streamId, WorkspaceContents? workspace, RecentChangeUndoPlans plans, DateTimeOffset now)
    {
        if (workspace is null) return Refuse("Choose an active workspace.", nameof(WorkspaceId));

        var owned = await plans.Within([new ChangeStreamId(streamId)]);
        var retained = RecentChangeWindow.Streams(WorkspaceId, workspace, owned.Select(entry => entry.Change));
        if (retained.FirstOrDefault(entry => entry.Id == ChangeId && entry.StreamId.Value == streamId) is not { } member) return Refuse(NotListed);
        if (member.BulkGroupId is not null) return Refuse(PartOfBulkEdit);

        return await Undo(owned, member.Contributed, member.Superseded, now);
    }

    // The change is undone by its source, which ends with the marker of its lane.
    static async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Undo(
        IReadOnlyList<OwnedChange> owned, ContributedChange change, bool superseded, DateTimeOffset now)
    {
        var (events, refusal) = await RecentChangeUndoPlans.Decide(owned.First(entry => ReferenceEquals(entry.Change, change)), now, superseded);
        return refusal is null
            ? Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(events)
            : Refuse(refusal.Message, reasonDetail: refusal.Code);
    }

    static ValidationResult Refuse(string message, string member = nameof(ChangeId), string? reasonDetail = null) =>
        ValidationResult.Error(message, [member], reasonDetail: reasonDetail);
}

public class UndoChangeValidator : CommandValidator<UndoChange>
{
    public UndoChangeValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ChangeId).GreaterThanOrEqualTo(0);
    }
}

/// <summary>
/// A recent change was undone by the event appended just before this one. It marks the entry in the Recent
/// changes list; the authored state itself is carried by that compensating event.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("change-undone")]
public record ChangeUndone(long ChangeId);
