using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;

namespace ForeverAtlas.Workspaces.Changes.History;

/// <summary>
/// A slice's contribution to Recent changes. The slice keeps a history read model of its own facts and the list and
/// undo ask it for its entries, so no central journal names the slice. Implementations are discovered through
/// <c>IInstancesOf&lt;IRecentChangeSource&gt;</c> and asked in <see cref="Name"/> order. Nothing here knows a slice.
/// </summary>
public interface IRecentChangeSource
{
    /// <summary>Gets the stable name of the source.</summary>
    string Name { get; }

    /// <summary>
    /// Gets the legacy kinds whose rows in the legacy journal of the source's lane this source now serves. The list
    /// drops those legacy entries and shows this source's entries instead; the legacy journal itself is never changed.
    /// </summary>
    IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; }

    /// <summary>Observes the source's retained changes on every stream it keeps; the list places each one by its stream.</summary>
    /// <param name="workspace">The workspace the list is for.</param>
    /// <param name="models">The read models to observe.</param>
    /// <returns>The source's retained changes.</returns>
    IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models);

    /// <summary>Plans the undo of the source's changes for one command.</summary>
    /// <param name="context">What the command has at hand.</param>
    /// <returns>The plan, or null when none of this source's changes can be undone.</returns>
    Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context);

    /// <summary>
    /// Reads the display-only entries on the named streams from protected snapshots. A source that returns no undo
    /// plan must provide these entries so they still count toward the command's retention window.
    /// </summary>
    /// <param name="context">What the command has at hand.</param>
    /// <param name="streams">The streams to look at.</param>
    /// <returns>The display-only changes recorded on those streams.</returns>
    Task<IEnumerable<ContributedChange>> ReadDisplayOnlyChanges(RecentChangeUndoContext context, IReadOnlyCollection<ChangeStreamId> streams) =>
        throw new InvalidOperationException($"Recent change source '{Name}' must provide a protected snapshot when it has no undo plan.");

    /// <summary>
    /// Gets the lane the source's changes are retained and undone in. Every change of a source is in this one lane; the
    /// list and undo set <see cref="ContributedChange.Lane"/> from it. A source that does not say is in the stream lane.
    /// </summary>
    RecentChangeLane Lane => RecentChangeLane.Stream;
}

/// <summary>
/// The lane a contributed change is retained and undone in, named for the legacy journal it follows. It decides the retention group, how the row and the
/// undo command name the change, and which marker follows its compensation.
/// </summary>
public enum RecentChangeLane
{
    /// <summary>
    /// A stream of its own: the newest 10 per stream, named by its stream in the row and the undo command, marked by
    /// <c>StreamChangeUndone</c> on that stream.
    /// </summary>
    Stream = 0,

    /// <summary>
    /// The workspace journal: the newest 50 shared by every workspace-journal change, on the workspace stream, named
    /// without a stream in the row and the undo command, marked by <c>ChangeUndone</c> on the workspace stream.
    /// </summary>
    Workspace = 1
}

/// <summary>
/// The members of a Recent changes row beyond those every change has. A source gives them when the legacy row it
/// replaces carried them, so the row stays the same.
/// </summary>
/// <param name="GoalId">The goal the change is about.</param>
/// <param name="GoalName">The name of that goal.</param>
/// <param name="PriorGoalName">The name the goal had before a rename.</param>
/// <param name="GoalCount">How many goals or changes the row stands for; 1 for a single change.</param>
/// <param name="OtherCharacterId">The second character the change involves, such as the kept character of a link.</param>
/// <param name="PinnedSection">The roster section a source pin is for.</param>
public record RecentChangeRowDetails(
    ForeverAtlas.Goals.Tree.AccountGoalId? GoalId = null,
    string? GoalName = null,
    string? PriorGoalName = null,
    int GoalCount = 1,
    CharacterId? OtherCharacterId = null,
    ForeverAtlas.Characters.Roster.SourcedSection? PinnedSection = null);

/// <summary>
/// One change a source contributes. <see cref="Id"/> is the sequence number of the event that made it, as for every
/// other entry; <see cref="AvailabilityAt"/> says whether it can be undone at an instant, by the rules of the source's history.
/// </summary>
/// <param name="StreamId">The stream the change was recorded on, which is what the undo command needs to find it.</param>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Change">The stable key of the kind of change, which the screen uses to describe the row.</param>
/// <param name="OwnerId">The character the change is about, when it is about one.</param>
/// <param name="Label">A short description of what the change involves, when there is one.</param>
/// <param name="ItemId">The item the change is about, when it is about one.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="AvailabilityAt">Whether the change can be undone at an instant.</param>
/// <param name="LegacyKind">The legacy kind the row keeps on the wire, when the source replaces one.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does; its row is then hidden.</param>
/// <param name="Workspace">The workspace the stream's events named, when they did; otherwise the stream is placed by its ID.</param>
/// <param name="Details">The extra members of the row, when the legacy row carried any.</param>
/// <param name="Lane">The lane of the change. The list and undo set it from <see cref="IRecentChangeSource.Lane"/>, so a source leaves it out.</param>
/// <param name="Refusals">How undo refuses the change when it is superseded or its target changed, when the legacy undo of its kind had words or a reason code of its own.</param>
/// <param name="Touches">
/// The parts of the journal the change wrote, as the legacy entry named them (such as <c>addon-setup:{id}</c>). A later
/// change in the same journal that touches one of them, and is neither undone nor the result of an undo, supersedes
/// this one, as in the legacy journal. Without any, only <see cref="AvailabilityAt"/> decides.
/// </param>
/// <param name="Bulk">
/// The bulk edit the change is the marker of, when it is one. Only Recent changes' own marker source gives it: the row
/// then stands for all the members, its availability is whether the list still keeps every one of them, and undoing it undoes them all.
/// </param>
public record ContributedChange(
    ChangeStreamId StreamId,
    long Id,
    DateTimeOffset At,
    RecentChangeKey Change,
    CharacterId? OwnerId,
    string? Label,
    ItemKey? ItemId,
    bool Undone,
    long? UndoOf,
    Func<DateTimeOffset, UndoAvailability> AvailabilityAt,
    RecentChangeKind? LegacyKind = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null,
    WorkspaceId? Workspace = null,
    RecentChangeRowDetails? Details = null,
    RecentChangeLane Lane = RecentChangeLane.Stream,
    RecentChangeRefusals? Refusals = null,
    IReadOnlyCollection<string>? Touches = null,
    BulkEditGroup? Bulk = null);

/// <summary>The members a bulk-edit marker stands for, as the marker recorded them.</summary>
/// <param name="GroupId">The bulk edit; its members carry it as <see cref="ContributedChange.BulkGroupId"/>.</param>
/// <param name="ChangeCount">How many changes the bulk edit made.</param>
/// <param name="StreamIds">The streams other than the workspace's that hold members.</param>
public record BulkEditGroup(Guid GroupId, int ChangeCount, Guid[] StreamIds);
