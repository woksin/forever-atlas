using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.MailRouting.History;

/// <summary>Mail routing's contribution to Recent changes: the changes on each rule's stream, and their undo.</summary>
public sealed class MailRoutingRuleChangeSource : IRecentChangeSource, IWorkspaceStreamHistory
{
    /// <inheritdoc/>
    public string Name => "mail-routing-rule";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind>
    {
        RecentChangeKind.MailRuleDefined, RecentChangeKind.MailRuleUpdated, RecentChangeKind.MailRuleRemoved, RecentChangeKind.MailRuleRestored
    };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<MailRoutingRuleHistory>(history => history.WorkspaceId == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public async Task<IEnumerable<RemovedStream>> GetStreams(WorkspaceId workspace, IReadModels models) =>
        (await models.Current<MailRoutingRuleHistory>(history => history.WorkspaceId == workspace))
            .Select(history => new RemovedStream(history.Id.Value, new MailRoutingRuleRemovedWithWorkspace()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new MailRoutingRuleUndoPlan(context));

    internal static RecentChangeKey KeyOf(RecentChangeKind kind) => kind switch
    {
        RecentChangeKind.MailRuleDefined => "mail-rule-defined",
        RecentChangeKind.MailRuleUpdated => "mail-rule-updated",
        RecentChangeKind.MailRuleRemoved => "mail-rule-removed",
        RecentChangeKind.MailRuleRestored => "mail-rule-restored",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}
