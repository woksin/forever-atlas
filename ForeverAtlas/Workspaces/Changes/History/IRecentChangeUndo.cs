using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workspaces.Changes.History;

/// <summary>Why a source refuses an undo. The code lets the screen translate the reason.</summary>
/// <param name="Message">The reason, in words.</param>
/// <param name="Code">The reason detail the screen translates, when there is one.</param>
public record RecentChangeRefusal(string Message, string? Code = null);

/// <summary>
/// A source's undo for one command. A command uses one plan per source for all its members, each decided against the
/// state the earlier members would leave. All the events of the command are appended once.
/// </summary>
public interface IRecentChangeUndo
{
    /// <summary>Gets the source's retained changes on the named streams, as the earlier members of the command left them.</summary>
    /// <param name="streams">The streams to look at.</param>
    /// <returns>The changes recorded on those streams.</returns>
    Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams);

    /// <summary>
    /// Decides the undo of one change that is available: the events that write the earlier state back, or the reason it
    /// is refused. The marker that the change was undone is added by the caller, after these events.
    /// </summary>
    /// <param name="stream">The stream the change was recorded on.</param>
    /// <param name="changeId">The change to undo.</param>
    /// <param name="now">The time of the command.</param>
    /// <returns>The events, or the refusal.</returns>
    Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now);

    /// <summary>Simulates the events decided for a member, so that later members of the same command see their effect.</summary>
    /// <param name="stream">The stream the change was recorded on.</param>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="events">The events decided for the member.</param>
    void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events);
}

/// <summary>
/// How the undo of a contributed change is refused when a later change superseded it or what it involves is no longer
/// as it left it. A source names the set the legacy undo of its kinds used, so the refusal and its reason code stay
/// the same; without one the refusal has the words of a stream change and no code.
/// </summary>
/// <param name="Superseded">The refusal when a later change was made to what the change involves.</param>
/// <param name="StateChanged">The refusal when what the change involves is no longer where the change left it.</param>
public record RecentChangeRefusals(RecentChangeRefusal Superseded, RecentChangeRefusal StateChanged)
{
    /// <summary>
    /// The refusals of the legacy kinds that carried a reason code: the workspace notes and the GDKP cash changes
    /// (<c>undoSuperseded</c> and <c>undoStateChanged</c>).
    /// </summary>
    public static readonly RecentChangeRefusals Coded = new(
        new(UndoProblem.Superseded.Message, UndoProblem.Superseded.Code), new(UndoProblem.StateChanged.Message, UndoProblem.StateChanged.Code));

    /// <summary>The refusals of the legacy goal, wanted-item and character-link kinds of the workspace journal, which carried no code.</summary>
    public static readonly RecentChangeRefusals GoalsAndWantedItems = new(
        new("A later change was made to a goal or wanted item this change involves. Undo the later change first."),
        new("The goal or wanted item is no longer where this change left it."));
}

/// <summary>What a command has at hand when it asks a source for its undo plan.</summary>
public sealed class RecentChangeUndoContext
{
    readonly UndoDependencies _dependencies;

    internal RecentChangeUndoContext(
        WorkspaceId workspaceId, WorkspaceContents workspace,
        Func<Guid, Task<CharacterDetail?>> character, UndoDependencies dependencies,
        IReadOnlyList<EventForEventSourceId>? decided = null)
    {
        Decided = decided ?? [];
        WorkspaceId = workspaceId;
        Workspace = workspace;
        Character = character;
        _dependencies = dependencies;
    }

    /// <summary>Gets the workspace of the command.</summary>
    public WorkspaceId WorkspaceId { get; }

    /// <summary>Gets what the workspace holds.</summary>
    public WorkspaceContents Workspace { get; }

    /// <summary>Gets a character as the command leaves it, so an archive undone earlier in a group is seen by a later undo.</summary>
    public Func<Guid, Task<CharacterDetail?>> Character { get; }

    /// <summary>
    /// Gets the events the earlier members of the command decided, in the order they will be appended; empty when one
    /// change is undone on its own. A plan whose decision depends on state another source writes back folds the events
    /// it knows over its own protected read, so undoing both in one group is decided as undoing them one after the other.
    /// </summary>
    public IReadOnlyList<EventForEventSourceId> Decided { get; }

    /// <summary>
    /// Reads a baseline through a protected read command, which answers with an <c>UndoSnapshot</c>. The command is
    /// protocol-only, like those in <c>UndoDependencies</c>, and is handled with the caller's read protection.
    /// </summary>
    /// <typeparam name="T">The read model.</typeparam>
    /// <param name="source">The event source the read is for.</param>
    /// <param name="command">The protected read command.</param>
    /// <returns>The read model, or null when there is none.</returns>
    public Task<T?> ReadProtected<T>(Guid source, object command) where T : class => _dependencies.ReadProtected<T>(source, command);

    /// <summary>
    /// Reads a hint through a protocol-only read command of the slice, which marks the read <c>[Unprotected]</c> with
    /// its reason. Nothing guards the answer: use it only for immutable data or limits a concurrent change may pass.
    /// </summary>
    /// <typeparam name="T">The answer of the read command.</typeparam>
    /// <param name="command">The advisory read command.</param>
    /// <returns>The answer.</returns>
    public Task<T> ReadAdvisory<T>(object command) where T : class => _dependencies.ReadAdvisory<T>(command);
}
