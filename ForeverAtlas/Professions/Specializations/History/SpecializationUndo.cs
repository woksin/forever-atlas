using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Professions.Specializations.Recording;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Professions.Specializations.History;

static class SpecializationUndo
{
    internal const string CharacterUnavailable = "Choose an active character in this workspace.";

    /// <summary>
    /// Decides the undo of a specialization note change: the note before it is written back when the character is
    /// still active in the workspace, the profession's note is the one the change left, and a cleared note still fits.
    /// </summary>
    /// <param name="workspace">The workspace of the command.</param>
    /// <param name="characterId">The character whose stream the change is on.</param>
    /// <param name="change">The change to undo.</param>
    /// <param name="character">The character as the command leaves it.</param>
    /// <param name="contents">What the workspace holds.</param>
    /// <param name="current">The character's notes now.</param>
    /// <returns>The compensating event, or the reason the undo is refused.</returns>
    internal static (object? Compensation, UndoProblem? Problem) Decide(
        WorkspaceId workspace, CharacterId characterId, SpecializationEntry change,
        CharacterDetail? character, WorkspaceContents? contents, CharacterSpecializations? current)
    {
        if (!CharacterSpecializations.IsActive(workspace, characterId, character, contents))
            return (null, new(CharacterUnavailable));
        var key = change.Profession.Value;
        if (current?.Find(key) != change.After ||
            (change.After is null && change.Before is not null && current?.Entries.Length >= CharacterSpecializations.MaximumEntries))
            return (null, UndoProblem.StateChanged);
        return (change.Before is { } before ? new ProfessionSpecializationRecorded(workspace, before)
            : new ProfessionSpecializationCleared(workspace, key), null);
    }
}

/// <summary>
/// The undo of specialization note changes for one command. Each character's history and notes are read once, through
/// protected reads, and every undone member folds its compensation into both, so a later member is decided against what
/// the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class SpecializationUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    readonly Dictionary<Guid, SpecializationHistory?> _histories = [];
    readonly Dictionary<Guid, CharacterSpecializations?> _notes = [];
    long _simulated = SimulatedBase;
    DateTimeOffset _now;

    /// <inheritdoc/>
    public async Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams)
    {
        List<ContributedChange> changes = [];
        foreach (var stream in streams)
        {
            if (await History(stream.Value) is { } history) changes.AddRange(history.ToChanges());
        }

        return changes;
    }

    /// <inheritdoc/>
    public async Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now)
    {
        _now = now;
        if (await History(stream.Value) is not { } history || history.Find(changeId) is not { } entry)
            return ([], Refused(UndoProblem.StateChanged));

        var (compensation, problem) = SpecializationUndo.Decide(
            context.WorkspaceId, history.Id, entry, await context.Character(stream.Value), context.Workspace, await Notes(stream.Value));
        return compensation is null
            ? ([], Refused(problem!))
            : ([new EventForEventSourceId(stream, compensation)], null);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        if (!_histories.TryGetValue(stream.Value, out var history) || history is null) return;

        foreach (var appended in events)
        {
            history = history.After(appended.Event, ++_simulated, _now);
            var notes = _notes.GetValueOrDefault(stream.Value);
            _notes[stream.Value] = appended.Event switch
            {
                ProfessionSpecializationRecorded recorded => CharacterSpecializations.Reduce(recorded, notes, EventContext.EmptyWithEventSourceId(history.Id)),
                ProfessionSpecializationCleared cleared => CharacterSpecializations.Reduce(cleared, notes),
                _ => notes
            };
        }

        // The marker of the undo follows its compensation.
        _histories[stream.Value] = history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    async Task<SpecializationHistory?> History(Guid stream)
    {
        if (!_histories.TryGetValue(stream, out var history))
            _histories[stream] = history = await context.ReadProtected<SpecializationHistory>(stream, new ReadUndoSpecializationHistory(stream));
        return history;
    }

    async Task<CharacterSpecializations?> Notes(Guid stream)
    {
        if (!_notes.TryGetValue(stream, out var notes))
            _notes[stream] = notes = await context.ReadProtected<CharacterSpecializations>(stream, new ReadUndoSpecializationNotes(stream));
        return notes;
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the notes of a character's stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoSpecializationHistory(Guid CharacterSource)
{
    public UndoSnapshot<SpecializationHistory> Handle([LookUpBy(nameof(CharacterSource))] SpecializationHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoSpecializationNotes(Guid CharacterSource)
{
    public UndoSnapshot<CharacterSpecializations> Handle([LookUpBy(nameof(CharacterSource))] CharacterSpecializations? notes) => UndoReadProtection.Snapshot(notes);
}
