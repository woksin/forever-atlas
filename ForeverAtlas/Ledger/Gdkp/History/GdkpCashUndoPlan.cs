using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Entries.Voiding;
using ForeverAtlas.Ledger.Gdkp.Removing;
using ForeverAtlas.Ledger.Gdkp.Revising;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Ledger.Gdkp.History;

/// <summary>
/// The undo of GDKP entry changes for one command. The history and the ledger entry of each stream are read once,
/// through protected reads, and every undone member folds its compensation into both, so a later member is decided
/// against what the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class GdkpCashUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    readonly Dictionary<Guid, GdkpCashHistory?> _histories = [];
    readonly Dictionary<Guid, LedgerEntry?> _entries = [];
    long _simulated = SimulatedBase;
    DateTimeOffset _now;

    /// <inheritdoc/>
    public async Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams)
    {
        List<ContributedChange> changes = [];
        foreach (var stream in streams.Select(stream => stream.Value).Distinct())
            changes.AddRange((await History(stream))?.ToChanges() ?? []);
        return changes;
    }

    /// <inheritdoc/>
    public async Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now)
    {
        _now = now;
        if (await History(stream.Value) is not { } history || history.Find(changeId) is not { } entry)
            return ([], Refused(UndoProblem.StateChanged));

        var (compensation, problem) = await GdkpCashUndo.Decide(
            context.WorkspaceId, context.Workspace, entry, await Entry(stream.Value), context.Character);
        return compensation is null
            ? ([], Refused(problem!))
            : ([new EventForEventSourceId(stream, compensation)], null);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        var id = stream.Value;
        if (!_histories.TryGetValue(id, out var history) || history is null) return;

        foreach (var appended in events.Select(entry => entry.Event).Where(IsCompensation))
        {
            history = history.After(appended, ++_simulated, _now);
            if (_entries.TryGetValue(id, out var entry)) _entries[id] = Fold(appended, entry);
        }

        // The marker of the undo follows its compensation.
        _histories[id] = history.Undo(changeId, ++_simulated);
    }

    static bool IsCompensation(object appended) => appended is LedgerEntryVoided or GdkpCashRevised or GdkpCashUnvoided;

    static LedgerEntry? Fold(object appended, LedgerEntry? entry) => appended switch
    {
        LedgerEntryVoided voided => LedgerEntry.Reduce(voided, entry),
        GdkpCashRevised revised => LedgerEntry.Reduce(revised, entry),
        GdkpCashUnvoided unvoided => LedgerEntry.Reduce(unvoided, entry),
        _ => entry
    };

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    async Task<GdkpCashHistory?> History(Guid stream)
    {
        if (!_histories.TryGetValue(stream, out var history))
            _histories[stream] = history = await context.ReadProtected<GdkpCashHistory>(stream, new ReadUndoGdkpCashHistory(stream));
        return history;
    }

    async Task<LedgerEntry?> Entry(Guid stream)
    {
        if (!_entries.TryGetValue(stream, out var entry))
            _entries[stream] = entry = await context.ReadProtected<LedgerEntry>(stream, new ReadUndoLedgerEntry(stream));
        return entry;
    }
}
