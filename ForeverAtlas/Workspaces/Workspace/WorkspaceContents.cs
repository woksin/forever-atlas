using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Workspaces.Workspace;

// This workspace-scoped index makes deletion and imports contend on the same decision source.
[ReadModel]
public record WorkspaceContents(WorkspaceId Id, bool IsDeleted, Guid[] CharacterIds, Guid[] BatchIds, bool IsDemo = false, Guid[]? ProductionPlanIds = null, WorkspaceItemInfoEntry[]? ItemInfo = null, Guid[]? LootWindowIds = null)
{
    public static WorkspaceContents Reduce(WorkspaceCreated created, WorkspaceContents? current, EventContext context) =>
        current ?? new(new(Guid.Parse(context.EventSourceId.Value)), false, [], [], created.IsDemo);

    public static WorkspaceContents Reduce(WorkspaceImportIndexed indexed, WorkspaceContents? current, EventContext context)
    {
        current ??= new(new(Guid.Parse(context.EventSourceId.Value)), false, [], []);
        return current.IsDeleted ? current : current with
        {
            CharacterIds = current.CharacterIds.Union(indexed.CharacterIds).ToArray(),
            BatchIds = [.. current.BatchIds, indexed.BatchId.Value]
        };
    }

    public static WorkspaceContents? Reduce(WorkspaceProductionPlanIndexed indexed, WorkspaceContents? current) =>
        current is { IsDeleted: false }
            ? current with { ProductionPlanIds = [.. (current.ProductionPlanIds ?? []).Union([indexed.PlanId])] }
            : current;

    public static WorkspaceContents Reduce(WorkspaceItemInfoIndexed indexed, WorkspaceContents? current, EventContext context)
    {
        current ??= new(new(Guid.Parse(context.EventSourceId.Value)), false, [], []);
        return current.IsDeleted ? current : current with
        {
            ItemInfo = [.. (current.ItemInfo ?? []).Concat(indexed.Items).GroupBy(item => item.Id)
                .Select(versions => versions.OrderByDescending(item => item.ObservedAt).First())]
        };
    }

    public static WorkspaceContents? Reduce(WorkspaceLootWindowsIndexed indexed, WorkspaceContents? current) =>
        current is { IsDeleted: false } ? current with { LootWindowIds = [.. (current.LootWindowIds ?? []).Union(indexed.Ids)] } : current;

    public static WorkspaceContents? Reduce(WorkspaceDeleted deleted, WorkspaceContents? current) =>
        current is null ? null : current with { IsDeleted = true, CharacterIds = [], BatchIds = [], ProductionPlanIds = [], ItemInfo = [], LootWindowIds = [] };
}

[EventType("workspace-import-indexed")]
public record WorkspaceImportIndexed(ImportBatchId BatchId, Guid[] CharacterIds)
{
    internal static EventForEventSourceId For(WorkspaceId workspace, AccountExport export) => new(workspace,
        new WorkspaceImportIndexed(ImportBatchId.For(workspace, export.BatchId), export.Characters
            .Select(character => CharacterId.For(workspace, export.AccountAlias, character.SourceCharacterKey).Value).ToArray()));
}

[EventType("workspace-production-plan-indexed")]
public record WorkspaceProductionPlanIndexed(Guid PlanId);

[EventType("workspace-item-info-indexed")]
public record WorkspaceItemInfoIndexed(WorkspaceItemInfoEntry[] Items);

public record WorkspaceItemInfoEntry(Guid Id, DateTimeOffset ObservedAt);

[EventType("workspace-loot-windows-indexed")]
public record WorkspaceLootWindowsIndexed(Guid[] Ids);
