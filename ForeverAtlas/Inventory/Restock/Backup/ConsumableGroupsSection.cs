using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using ForeverAtlas.Inventory.Restock.Substitutions.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Inventory.Restock.Backup;

/// <summary>
/// The consumable substitution groups the player defined. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportConsumableGroups.AddConsumableGroups</c>, the <c>ConsumableGroups</c> row of <c>WorkspaceMerge</c> and
/// <c>Exporting.ConsumableGroupLimits</c>).
/// </summary>
[Scoped]
public sealed class ConsumableGroupsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => "consumableGroups";

    public int MaximumEntries => ConsumableGroup.MaximumGroups;

    public IReadOnlyList<string> DependsOn => [];

    // Restore step 60, compare step 420, NotMerged slot 40 (a merge reports it as not merged when the file's groups are left out).
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new(["consumableGroups"], ConsumableGroup.MaximumGroups, WorkspaceBackupLegacy.CapOrder("consumableGroups")),
        new(["consumableGroups", "*", "itemIds"], ConsumableGroup.MaximumMembers, WorkspaceBackupLegacy.CapOrder("consumableGroups", "*", "itemIds"))
    ];

    // The export names the section when there are too many groups and the members section when one group holds too many.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    public IEnumerable<ExportOverLimit> OverLimits(JsonElement? captured, BackupCaptureContext context)
    {
        var groups = captured is { } value ? value.Deserialize<ConsumableGroupBackup[]>(context.Json) ?? [] : [];
        if (groups.Length > ConsumableGroup.MaximumGroups)
            yield return new(WorkspaceImportSections.ConsumableGroups, groups.Length, ConsumableGroup.MaximumGroups);
        var largest = groups.Select(group => group.ItemIds.Length).DefaultIfEmpty().Max();
        if (largest > ConsumableGroup.MaximumMembers)
            yield return new(WorkspaceImportSections.ConsumableGroupMembers, largest, ConsumableGroup.MaximumMembers);
    }

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var groups = ((await models.GetInstanceById<ConsumableGroupBook>(context.Workspace.Value).WaitAsync(cancellationToken))?.Groups ?? [])
            .OrderBy(group => group.Id.Value).ToArray();
        return groups.Length == 0 ? null : JsonSerializer.SerializeToElement(groups.Select(ConsumableGroupBackup.From).ToArray(), context.Json);
    }

    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<ConsumableGroupBackup[]>(json);

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The destination as the protected read of the command holds it; no groups is an absent value.
    public BackupGuarded? Guarded(BackupGuardedReads reads, JsonSerializerOptions json) =>
        new(reads.Get<ConsumableGroupBook>()?.Groups is { Length: > 0 } groups
            ? JsonSerializer.SerializeToElement(groups.OrderBy(group => group.Id.Value).Select(ConsumableGroupBackup.From).ToArray(), json)
            : null);

    // The groups the destination holds, from the guarded book, for the conflict check of the comparison.
    public Task<object?> LoadDestination(BackupDestination destination, CancellationToken cancellationToken) =>
        Task.FromResult<object?>(destination.Merging
            ? (destination.Guarded.Get<ConsumableGroupBook>()?.Groups ?? []).Select(group => ConsumableGroupBackup.From(group).ToGroup()).ToArray()
            : Array.Empty<ConsumableGroup>());

    // Add-only and disjoint: a new group that shares a name or a member with a group of the destination is shown as differing.
    public void Matched(string group, BackupMatchRows rows)
    {
        var held = rows.Destination as ConsumableGroup[] ?? [];
        for (var index = 0; index < rows.Rows.Count; index++)
        {
            if (rows.Rows[index].State == BackupMatchState.New &&
                rows.Rows[index].Incoming.Value.Deserialize<ConsumableGroupBackup>(JsonSerializerOptions.Web)!.ToGroup() is var incoming &&
                held.Any(incoming.ConflictsWith))
                rows.Mark(index, BackupMatchState.Conflicting);
        }
    }

    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, ConsumableGroup.MaximumGroups) { Placement = BackupRowPlacement.Keyed }];

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (value.Deserialize<ConsumableGroupBackup[]>(side.Json) ?? []).Where(group => group is not null).Select(group => new BackupEntry(
            null, group.Id.ToString("N"), Text(group.Name.Trim(), group.ItemIds.Order().ToArray()),
            JsonSerializer.SerializeToElement(group, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var workspace = context.Workspace;
        var code = WorkspaceImportWarnings.RestockTemplateItemNotInCatalog;

        // An absent or empty section records nothing and has no row.
        if (value.Deserialize<ConsumableGroupBackup[]>(context.Json) is not { Length: > 0 } entries) return new([], 0, code) { Summaries = [] };
        if (!ConsumableGroupBackup.Valid(entries))
            return new([], 0, code) { Refusal = $"The consumable substitution groups section {Invalid}", Summaries = [] };

        // Every entry is recorded; the row counts the entries, and none is left out.
        return new([.. entries.Select(entry => new EventForEventSourceId(workspace, new ConsumableGroupSaved(workspace, entry.ToGroup())))], 0, code);
    }

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);
}
