using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Monads;
using Cratis.Types;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.WeaponSkills.Tracking;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workspaces.Changes.UndoingGroup;

/// <summary>
/// Undoes several recent changes as one step (ADR 0189), which is how a bulk edit gets its single Undo. The changes
/// are undone newest first. Each one is decided by the slice that owns it, with the same rules as
/// <see cref="UndoChange"/>, against the state the previous compensations would leave. If any is refused, nothing is
/// appended. A recorded bulk edit resolves its members from the list and appends <see cref="BulkEditUndone"/> with
/// their compensations and undo markers. Changes recorded on streams of their own (ADR 0202) are looked up on the
/// streams named in <see cref="StreamIds"/>, as their rows in the Recent changes list give them; a group may mix both.
/// </summary>
[Command]
public record UndoChanges(WorkspaceId WorkspaceId, long[] ChangeIds, Guid[]? StreamIds = null) : ICanProvideEventSourceId
{
    /// <summary>
    /// Each undo adds one entry to the recent changes and can push the oldest one out. With at most half the list in a
    /// group, the newest changes can always be undone together before any of them is pushed out.
    /// </summary>
    public const int MaximumChanges = RecentChangeLimits.MaximumWorkspaceEntries / 2;

    const string TooOld = "Nothing was undone. These changes are too old to undo together; undo them one by one under Recent changes.";

    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(
        WorkspaceContents? workspace, TimeProvider clock, ICommandPipeline pipeline,
        CancellationToken cancellationToken, IInstancesOf<IRecentChangeSource>? sources = null) =>
        DecideGroup(workspace, new(pipeline, cancellationToken), clock, sources: sources);

    internal async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> DecideGroup(
        WorkspaceContents? workspace, UndoDependencies dependencies, TimeProvider clock,
        BulkMarker? marker = null, IInstancesOf<IRecentChangeSource>? sources = null)
    {
        if (workspace is { IsDeleted: true }) return Refuse("Choose an active workspace.", nameof(WorkspaceId));

        // Characters are read through the group, so an archive or link undone earlier in the group is seen by a later
        // undo that needs the character active. The plans also see the events decided so far, so a member is decided
        // against what another source's earlier member writes back.
        var characters = new GroupCharacters(dependencies);
        var events = new List<EventForEventSourceId>();
        var plans = RecentChangeUndoPlans.For(sources, WorkspaceId, workspace, characters.At, dependencies, events);
        ChangeStreamId[] streamIds = [.. (StreamIds ?? []).Distinct().Select(id => new ChangeStreamId(id))];

        // The changes the sources' own histories serve on the named streams, with the per-stream retention of the list.
        async Task<(IReadOnlyList<OwnedChange> Owned, IReadOnlyList<WindowEntry> Window)> Retained()
        {
            var owned = await plans.Within(streamIds);
            return (owned, RecentChangeWindow.Streams(WorkspaceId, workspace, owned.Select(entry => entry.Change)));
        }

        // The workspace journal as the list shows it: the entries contributed in the workspace lane, under the one shared cap.
        async Task<(IReadOnlyList<OwnedChange> Owned, IReadOnlyList<WorkspaceWindowEntry> Journal)> OnWorkspace()
        {
            var owned = await plans.OnWorkspace();
            return (owned, RecentChangeWindow.WorkspaceJournal(WorkspaceId, owned.Select(entry => entry.Change)));
        }

        var (_, window) = await Retained();
        var (_, workspaceEntries) = await OnWorkspace();

        // A single ID that names the marker of a bulk edit stands for all its members. The marker is read from the journal as
        // the list shows it: the one Recent changes' own marker source contributes.
        if (marker is null && ChangeIds is [var single] && workspaceEntries.FirstOrDefault(entry => entry.Id == single)?.Marker is { } found)
            return await new UndoChanges(WorkspaceId, [], found.Group.StreamIds).DecideGroup(workspace, dependencies, clock, found, sources);

        long[] ids = [.. ChangeIds.Distinct().OrderByDescending(id => id)];
        if (marker?.Group is { } group)
        {
            if (workspace is not { IsDeleted: false } || marker.Undone || clock.GetUtcNow() - marker.At > RecentChangeLimits.UndoWindow)
                return Refuse("This bulk edit can no longer be undone.");
            ids = [.. workspaceEntries.Where(entry => entry.BulkGroupId == group.GroupId).Select(entry => entry.Id)
                .Concat(window.Where(entry => entry.BulkGroupId == group.GroupId).Select(entry => entry.Id)).OrderDescending()];
            if (ids.Length != group.ChangeCount) return Refuse("The entire bulk edit is no longer in the recent changes list. Nothing was undone.");
        }
        else if (workspaceEntries.Any(entry => ids.Contains(entry.Id) && (entry.Marker is not null || entry.BulkGroupId is not null)) ||
                 window.Any(entry => ids.Contains(entry.Id) && entry.BulkGroupId is not null))
        {
            return Refuse("Undo the whole bulk edit from Recent changes.");
        }
        if (ids.Length == 0) return Refuse("Choose at least one recent change.");
        if (ids.Any(id => !workspaceEntries.Any(entry => entry.Id == id) && !window.Any(entry => entry.Id == id)))
            return Refuse("One of those changes is no longer in the recent changes list. Nothing was undone.");

        var now = clock.GetUtcNow();
        foreach (var id in ids)
        {
            // Each undo adds an entry, which can push the oldest one out. A member is looked up as the earlier members left
            // the list: one that would be gone before its turn is not guessed at.
            var (offered, journalNow) = await OnWorkspace();
            OwnedChange owned;
            bool superseded;
            if (journalNow.FirstOrDefault(entry => entry.Id == id) is { } listed)
            {
                owned = offered.First(entry => ReferenceEquals(entry.Change, listed.Contributed));
                superseded = listed.Superseded;
            }
            else if (await Retained() is var (current, retained) && retained.FirstOrDefault(entry => entry.Id == id) is { } member)
            {
                owned = current.First(entry => ReferenceEquals(entry.Change, member.Contributed));
                superseded = member.Superseded;
            }
            else
            {
                return Refuse(TooOld);
            }

            // The member is undone through its source. The last event is the marker of the undo; the rest are what the source wrote back.
            var (decided, refusal) = await RecentChangeUndoPlans.Decide(owned, now, superseded);
            if (refusal is not null) return Refuse($"Nothing was undone. {refusal.Message}", reasonDetail: refusal.Code);

            owned.Plan?.Applied(owned.Change.StreamId, owned.Change.Id, [.. decided.Take(decided.Count - 1)]);
            foreach (var appended in decided) await characters.Apply(Guid.Parse(appended.EventSourceId.Value), appended.Event);
            events.AddRange(decided);
        }

        if (marker is not null) events.Add(new(WorkspaceId, new BulkEditUndone(marker.Id)));
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(events);
    }

    static ValidationResult Refuse(string message, string member = nameof(ChangeIds), string? reasonDetail = null) =>
        ValidationResult.Error(message, [member], reasonDetail: reasonDetail);
}

/// <summary>
/// The characters a group undo reads, each once through its protected read. <see cref="Apply"/> folds each decided
/// event in, so a later member sees the characters the earlier ones leave.
/// </summary>
sealed class GroupCharacters(UndoDependencies dependencies)
{
    readonly Dictionary<Guid, CharacterDetail?> _characters = [];

    internal async Task<CharacterDetail?> At(Guid id)
    {
        if (!_characters.TryGetValue(id, out var character)) _characters[id] = character = await dependencies.CharacterAt(id);
        return character;
    }

    /// <summary>Folds an event the undo will append into the character of its stream, with the reducers of <see cref="CharacterDetail"/>.</summary>
    /// <param name="streamId">The stream the event goes to.</param>
    /// <param name="appended">The event.</param>
    /// <returns>Awaitable task.</returns>
    internal async Task Apply(Guid streamId, object appended)
    {
        switch (appended)
        {
            case CharacterRestored restored: _characters[streamId] = CharacterDetail.Reduce(restored, await At(streamId)); break;
            case CharacterIdentityReleased released: _characters[streamId] = CharacterDetail.Reduce(released, await At(streamId)); break;
            case CharacterRolesSet set: _characters[streamId] = CharacterDetail.Reduce(set, await At(streamId)); break;
            case TrackedWeaponTypeSet set: _characters[streamId] = CharacterDetail.Reduce(set, await At(streamId)); break;
            case SectionSourcePreferenceSet set: _characters[streamId] = CharacterDetail.Reduce(set, await At(streamId)); break;
        }
    }
}

public class UndoChangesValidator : CommandValidator<UndoChanges>
{
    public UndoChangesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.StreamIds)
            .Must(ids => ids is null || ids.Length <= UndoChanges.MaximumChanges)
            .WithMessage($"Name at most {UndoChanges.MaximumChanges} streams.");
        RuleFor(command => command.ChangeIds)
            .Must(ids => ids is { Length: > 0 and <= UndoChanges.MaximumChanges } && ids.All(id => id >= 0) && ids.Distinct().Count() == ids.Length)
            .WithMessage($"Choose between 1 and {UndoChanges.MaximumChanges} recent changes, each once.");
    }
}
