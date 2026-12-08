using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Characters.Identity.Linking.History;

/// <summary>
/// The undo of character links for one command. The history is read once, through a protected read, and the links
/// of the workspace are those the command was given. Every undone member folds its unlinking into both, so a later
/// member is decided against what the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class CharacterLinkUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Sequence numbers the simulated events take; real ones stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    CharacterLinkHistory? _history;
    bool _historyRead;
    CharacterIdentityRoute[] _routes = context.Workspace.IdentityRoutes ?? [];
    long _simulated = SimulatedBase;
    DateTimeOffset _now;

    bool IsWorkspace(ChangeStreamId stream) => stream.Value == context.WorkspaceId.Value;

    /// <inheritdoc/>
    public async Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams) =>
        streams.Any(IsWorkspace) && await History() is { } history ? history.ToChanges() : [];

    /// <inheritdoc/>
    public async Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now)
    {
        _now = now;
        if (!IsWorkspace(stream) || await History() is not { } history || history.Find(changeId) is not { } entry)
            return ([], new(UndoProblem.StateChanged.Message, UndoProblem.StateChanged.Code));

        // Within a group the earlier members have already changed the history, so the entry is checked against it again.
        if (RecentChangeUndoPlans.Unavailable(history.AvailabilityOf(entry, now), RecentChangeRefusals.GoalsAndWantedItems) is { } unavailable)
            return ([], unavailable);

        return history.DecideUndo(entry, _routes);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        if (_history is null || !IsWorkspace(stream)) return;

        // Every event takes a sequence number, also the release on the alias's stream, as the append will give them.
        foreach (var appended in events)
        {
            var at = EventContext.EmptyWithEventSourceId(context.WorkspaceId) with { SequenceNumber = (ulong)++_simulated, Occurred = _now };
            if (appended.Event is not CharacterIdentitiesUnlinked unlinked) continue;

            _history = _history.After(unlinked, at);
            _routes = [.. _routes.Where(route => route.AliasCharacterId != unlinked.AliasCharacterId.Value)];
        }

        // The marker of the undo follows its events.
        _history = _history.Undo(changeId, ++_simulated);
    }

    async Task<CharacterLinkHistory?> History()
    {
        if (!_historyRead)
        {
            _history = await context.ReadProtected<CharacterLinkHistory>(context.WorkspaceId.Value, new ReadUndoCharacterLinkHistory(context.WorkspaceId));
            _historyRead = true;
        }

        return _history;
    }
}

// Protocol-only protected read of the undo plan, like those in UndoDependencies: the link history of the workspace stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoCharacterLinkHistory(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<CharacterLinkHistory> Handle([LookUpBy(nameof(WorkspaceSource))] CharacterLinkHistory? history) => UndoReadProtection.Snapshot(history);
}
