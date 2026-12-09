using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.WeaponSkills.Tracking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Characters;

/// <summary>
/// What a slice's history of changes on a character's stream offers the undo of Recent changes: its rows, the decision
/// to undo one of them, and itself as a compensation and its marker leave it.
/// </summary>
/// <typeparam name="TSelf">The history.</typeparam>
interface ICharacterChangeHistory<TSelf>
{
    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    IEnumerable<ContributedChange> ToChanges();

    /// <summary>Decides the undo of one retained change.</summary>
    /// <param name="changeId">The change.</param>
    /// <param name="workspace">The workspace of the command.</param>
    /// <param name="character">The character as the command leaves it.</param>
    /// <returns>The compensating event, or the reason the undo is refused.</returns>
    (object? Compensation, RecentChangeRefusal? Refusal) DecideUndo(long changeId, WorkspaceId workspace, CharacterDetail? character);

    /// <summary>Folds one event as the append will. <paramref name="id"/> stands in for the sequence number the event will get.</summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The stand-in sequence number.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history as the event leaves it.</returns>
    TSelf After(object appended, long id, DateTimeOffset at);

    /// <summary>Marks the change undone, and the entry just before the marker as its compensation.</summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    TSelf Undo(long changeId, long markerSequence);
}

/// <summary>
/// The undo of one slice's changes on character streams for one command. Each character's history is read once, through
/// a protected read, and every undone member folds its compensation into the history and the character, so a later
/// member is decided against what the earlier ones leave.
/// </summary>
/// <typeparam name="THistory">The slice's history.</typeparam>
/// <param name="context">What the command has at hand.</param>
/// <param name="read">The protected read of a character's history.</param>
sealed class CharacterChangeUndoPlan<THistory>(RecentChangeUndoContext context, Func<Guid, object> read) : IRecentChangeUndo
    where THistory : class, ICharacterChangeHistory<THistory>
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    readonly Dictionary<Guid, THistory?> _histories = [];
    readonly Dictionary<Guid, CharacterDetail?> _characters = [];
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
        if (await History(stream.Value) is not { } history)
            return ([], CharacterChangeRefusals.StateChanged);

        var (compensation, refusal) = history.DecideUndo(changeId, context.WorkspaceId, await Character(stream.Value));
        return compensation is null
            ? ([], refusal ?? CharacterChangeRefusals.StateChanged)
            : ([new EventForEventSourceId(stream, compensation)], null);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        if (!_histories.TryGetValue(stream.Value, out var history) || history is null) return;

        foreach (var appended in events)
        {
            history = history.After(appended.Event, ++_simulated, _now);
            if (_characters.TryGetValue(stream.Value, out var character))
                _characters[stream.Value] = CharacterChangeRefusals.Fold(appended.Event, character);
        }

        // The marker of the undo follows its compensation.
        _histories[stream.Value] = history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    async Task<THistory?> History(Guid stream)
    {
        if (!_histories.TryGetValue(stream, out var history))
            _histories[stream] = history = await context.ReadProtected<THistory>(stream, read(stream));
        return history;
    }

    async Task<CharacterDetail?> Character(Guid stream)
    {
        if (!_characters.TryGetValue(stream, out var character))
            _characters[stream] = character = await context.Character(stream);
        return character;
    }
}

/// <summary>The refusals the undo of a character's authored changes shares, worded as the stream journal worded them.</summary>
static class CharacterChangeRefusals
{
    internal static readonly RecentChangeRefusal StateChanged = new(UndoProblem.StateChanged.Message, UndoProblem.StateChanged.Code);

    internal static readonly RecentChangeRefusal Retired = new("That character is archived or linked to another. Restore it first.");

    /// <summary>Whether the character is active in the workspace, as when the change was made by hand.</summary>
    /// <param name="character">The character.</param>
    /// <param name="workspace">The workspace of the command.</param>
    /// <returns>True when the character has changes to undo.</returns>
    internal static bool IsActive(CharacterDetail? character, WorkspaceId workspace) =>
        character is { RetiredAt: null } && character.WorkspaceId == workspace;

    /// <summary>The character as a compensating event leaves it.</summary>
    /// <param name="appended">The event.</param>
    /// <param name="character">The character before it.</param>
    /// <returns>The character after it.</returns>
    internal static CharacterDetail? Fold(object appended, CharacterDetail? character) => appended switch
    {
        CharacterRolesSet set => CharacterDetail.Reduce(set, character),
        TrackedWeaponTypeSet set => CharacterDetail.Reduce(set, character),
        SectionSourcePreferenceSet set => CharacterDetail.Reduce(set, character),
        CharacterRestored restored => CharacterDetail.Reduce(restored, character),
        _ => character
    };
}
