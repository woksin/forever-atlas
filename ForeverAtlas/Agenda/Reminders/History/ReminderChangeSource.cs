using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.Reminders.History;

/// <summary>Reminders' contribution to Recent changes: the changes each reminder's own history keeps, and their undo.</summary>
public sealed class ReminderChangeSource : IRecentChangeSource, IWorkspaceStreamHistory
{
    internal static readonly RecentChangeKey Created = "reminder-created";
    internal static readonly RecentChangeKey Snoozed = "reminder-snoozed";
    internal static readonly RecentChangeKey Completed = "reminder-completed";
    internal static readonly RecentChangeKey Advanced = "reminder-advanced";
    internal static readonly RecentChangeKey CharacterChanged = "reminder-character-changed";
    internal static readonly RecentChangeKey PutBack = "reminder-put-back";
    internal static readonly RecentChangeKey Removed = "reminder-removed";

    // The kind each key keeps on the wire. The entries an undo creates (put back, removed) have no inverse.
    static readonly Dictionary<RecentChangeKey, RecentChangeKind> _kinds = new()
    {
        [Created] = RecentChangeKind.ReminderCreated,
        [Snoozed] = RecentChangeKind.ReminderSnoozed,
        [Completed] = RecentChangeKind.ReminderCompleted,
        [Advanced] = RecentChangeKind.ReminderAdvanced,
        [CharacterChanged] = RecentChangeKind.ReminderCharacterChanged,
        [PutBack] = RecentChangeKind.ReminderPutBack,
        [Removed] = RecentChangeKind.ReminderRemoved
    };

    /// <inheritdoc/>
    public string Name => "reminder";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = _kinds.Values.ToHashSet();

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<ReminderHistory>(history => history.WorkspaceId == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public async Task<IEnumerable<RemovedStream>> GetStreams(WorkspaceId workspace, IReadModels models) =>
        (await models.Current<ReminderHistory>(history => history.WorkspaceId == workspace))
            .Select(history => new RemovedStream(history.Id.Value, new ReminderRemovedWithWorkspace()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new ReminderUndoPlan(context));

    internal static RecentChangeKind? LegacyKindOf(RecentChangeKey change) => _kinds.TryGetValue(change, out var kind) ? kind : null;

    internal static bool HasInverse(RecentChangeKey change) =>
        change == Created || change == Snoozed || change == Completed || change == Advanced || change == CharacterChanged;
}
