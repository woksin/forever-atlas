using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Settings.Addons.Loadout.Marking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Settings.Addons.Loadout.Backup;

/// <summary>Backs up the current player marks, not the Connector's re-readable add-on observations.</summary>
[Scoped]
public sealed class AddonNotWantedSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "The file contains invalid or duplicate add-on names marked as not wanted.";

    public string Name => "addonNotWanted";
    public int MaximumEntries => AddonLoadoutReport.MaximumRows;
    public IReadOnlyList<string> DependsOn => [];
    public WorkspaceBackupPosition Position => new(Restore: 600, Compare: -1, Shape: 1010, NotMerged: 140);
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        if (context.Audience == BackupAudience.MergeSnapshot || context.IsDemo) return null;
        var loadout = await models.GetInstanceById<AddonLoadout>(context.Workspace.Value).WaitAsync(cancellationToken);
        return loadout?.NotWanted is { Length: > 0 } names
            ? JsonSerializer.SerializeToElement(names.Order(AddonLoadoutReport.Names), context.Json) : null;
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) =>
        value.ValueKind == JsonValueKind.Null || ReadNames(value) is not null ? null : Invalid;

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<string>());

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (context.IsMerge) return new([], 0, string.Empty) { Summaries = [] };
        if (ReadNames(value) is not { } names) return Refused(Invalid);
        if (context.CheckEventBudget(names.Length) is { } refusal) return Refused(refusal);

        var events = names.Select(name => new EventForEventSourceId(context.Workspace, new AddonNotWantedSet(name, true))).ToArray();
        return new(events, 0, string.Empty) { Summaries = names.Length == 0 ? [] : [new(Name, names.Length, 0)] };
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    string[]? ReadNames(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() > MaximumEntries) return null;
        var names = new HashSet<string>(AddonLoadoutReport.Names);
        foreach (var entry in value.EnumerateArray())
            if (ReadName(entry) is not { } name || !names.Add(name)) return null;
        return [.. names.Order(AddonLoadoutReport.Names)];
    }

    static string? ReadName(JsonElement entry) => entry.ValueKind == JsonValueKind.String && entry.GetString() is { } name &&
        AddonLoadoutReport.ValidName(name) ? name : null;

    static BackupSectionPlan Refused(string reason) => new([], 0, string.Empty) { Refusal = reason };
}
