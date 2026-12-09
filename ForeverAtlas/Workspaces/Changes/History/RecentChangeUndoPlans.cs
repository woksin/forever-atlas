using Cratis.Chronicle.EventSequences;
using Cratis.Types;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workspaces.Changes.History;

/// <summary>A contributed change together with the plan of the source that owns it.</summary>
/// <param name="Plan">The source's plan for this command; null when the source offers none, so its changes are listed but never undone.</param>
/// <param name="Change">The contributed change.</param>
internal sealed record OwnedChange(IRecentChangeUndo? Plan, ContributedChange Change);

/// <summary>
/// The sources' undo plans for one command: one plan per source, built the first time it is needed and used for every
/// member of the command, in <see cref="IRecentChangeSource.Name"/> order. With no source, nothing is owned and no
/// change is listed.
/// </summary>
internal sealed class RecentChangeUndoPlans
{
    readonly IRecentChangeSource[] _sources;
    readonly RecentChangeUndoContext? _context;
    readonly Dictionary<string, IRecentChangeUndo?> _plans = [];

    RecentChangeUndoPlans(IRecentChangeSource[] sources, RecentChangeUndoContext? context)
    {
        _sources = sources;
        _context = context;
    }

    /// <summary>Gets a value indicating whether any source contributes.</summary>
    internal bool Any => _sources.Length > 0 && _context is not null;

    /// <summary>Creates the plans of a command.</summary>
    /// <param name="sources">The discovered sources, when there are any.</param>
    /// <param name="workspaceId">The workspace of the command.</param>
    /// <param name="workspace">What the workspace holds; without it nothing is owned.</param>
    /// <param name="character">A character as the command leaves it.</param>
    /// <param name="dependencies">The protected reads of the command.</param>
    /// <param name="decided">The events the command has decided so far, which a group keeps adding to; none when one change is undone.</param>
    /// <returns>The plans.</returns>
    internal static RecentChangeUndoPlans For(
        IInstancesOf<IRecentChangeSource>? sources, WorkspaceId workspaceId, WorkspaceContents? workspace,
        Func<Guid, Task<CharacterDetail?>> character, UndoDependencies dependencies,
        IReadOnlyList<EventForEventSourceId>? decided = null) =>
        new([.. (sources?.AsEnumerable() ?? []).OrderBy(source => source.Name, StringComparer.Ordinal)],
            workspace is null ? null : new RecentChangeUndoContext(workspaceId, workspace, character, dependencies, decided));

    /// <summary>The stream-lane contributed changes on the named streams that belong to the workspace, with their plans.</summary>
    /// <param name="streams">The streams to look at.</param>
    /// <returns>The changes, in source order.</returns>
    internal Task<IReadOnlyList<OwnedChange>> Within(IReadOnlyCollection<ChangeStreamId> streams) =>
        Any && streams.Count > 0 ? Owned(RecentChangeLane.Stream, streams) : Task.FromResult<IReadOnlyList<OwnedChange>>([]);

    /// <summary>
    /// The workspace-lane contributed changes of the workspace journal, with their plans. Only the sources of that lane
    /// are asked, and only for the workspace stream; the undo command names no stream for them.
    /// </summary>
    /// <returns>The changes, in source order.</returns>
    internal Task<IReadOnlyList<OwnedChange>> OnWorkspace() =>
        Any ? Owned(RecentChangeLane.Workspace, [new ChangeStreamId(_context!.WorkspaceId.Value)]) : Task.FromResult<IReadOnlyList<OwnedChange>>([]);

    async Task<IReadOnlyList<OwnedChange>> Owned(RecentChangeLane lane, IReadOnlyCollection<ChangeStreamId> streams)
    {
        List<OwnedChange> owned = [];
        foreach (var source in _sources.Where(source => source.Lane == lane))
        {
            // Display-only rows still count toward the same retention window the list shows.
            var plan = await PlanOf(source);
            var changes = plan is not null
                ? await plan.Changes(streams)
                : await source.ReadDisplayOnlyChanges(_context!, streams);
            foreach (var change in changes.Select(change => RecentChangeWindow.InLane(source, change)))
            {
                if (streams.Contains(change.StreamId) && IsListed(change)) owned.Add(new(plan, change));
            }
        }

        return owned;
    }

    /// <summary>
    /// Decides the undo of a contributed change: the refusals of an unavailable change are those of every other
    /// stream change unless the change names the legacy ones of its kind, then the source decides. The events end with the marker that the change was undone: in the
    /// stream lane <see cref="StreamChangeUndone"/> on the change's stream, in the workspace lane <see cref="ChangeUndone"/>
    /// on the workspace stream.
    /// </summary>
    /// <param name="owned">The change and its plan.</param>
    /// <param name="now">The time of the command.</param>
    /// <param name="superseded">Whether a later change in the journal touches what this one wrote, as the window found.</param>
    /// <returns>The events, or the refusal.</returns>
    internal static async Task<(IReadOnlyList<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(
        OwnedChange owned, DateTimeOffset now, bool superseded = false)
    {
        if (owned.Plan is not { } plan) return ([], Unavailable(UndoAvailability.NotSupported));
        var availability = RecentChangeWindow.AvailabilityOf(owned.Change, superseded, now);
        if (Unavailable(availability, owned.Change.Refusals) is { } unavailable) return ([], unavailable);

        var (events, refusal) = await plan.Decide(owned.Change.StreamId, owned.Change.Id, now);
        if (refusal is not null) return ([], refusal);

        EventForEventSourceId[] decided = [.. events];
        object marker = owned.Change.Lane == RecentChangeLane.Workspace ? new ChangeUndone(owned.Change.Id) : new StreamChangeUndone(owned.Change.Id);
        return ([.. decided, new EventForEventSourceId(owned.Change.StreamId, marker)], null);
    }

    /// <summary>
    /// The refusal of a change that is not available, worded as for every other stream change. A superseded change, or
    /// one whose target changed, is refused with the legacy words and reason code of its kind when the change names them.
    /// </summary>
    /// <param name="availability">The availability.</param>
    /// <param name="refusals">The legacy refusals of the change's kind, when it has its own.</param>
    /// <returns>The refusal, or null when the change is available.</returns>
    internal static RecentChangeRefusal? Unavailable(UndoAvailability availability, RecentChangeRefusals? refusals = null) => availability switch
    {
        UndoAvailability.Available => null,
        UndoAvailability.Undone => new("That change was already undone."),
        UndoAvailability.Superseded => refusals?.Superseded ?? new(UndoProblem.Superseded.Message),
        UndoAvailability.NotSupported => new("This kind of change cannot be undone here. Make the change by hand instead."),
        UndoAvailability.Expired => new($"Only changes from the last {RecentChangeLimits.UndoWindow.Days} days can be undone."),
        _ => refusals?.StateChanged ?? new(UndoProblem.StateChanged.Message)
    };

    bool IsListed(ContributedChange change) => change.Lane == RecentChangeLane.Workspace
        ? RecentChangeWindow.IsOnWorkspace(change, _context!.WorkspaceId)
        : RecentChangeWindow.BelongsTo(change.StreamId.Value, change.Workspace, _context!.WorkspaceId, _context.Workspace);

    async Task<IRecentChangeUndo?> PlanOf(IRecentChangeSource source)
    {
        if (!_plans.TryGetValue(source.Name, out var plan)) _plans[source.Name] = plan = await source.PlanUndo(_context!);
        return plan;
    }
}
