using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Settings.SetupVault.Backup;

/// <summary>The player's addon setup vault. Its content is private: it is only exported to the player and kept in stored backups, never
/// for the demo workspace, and nothing here reads it into a message, a row's content or a log.</summary>
[Scoped]
public sealed class AddonSetupVaultSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";
    static readonly JsonSerializerOptions Reading = new(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true };

    public string Name => "addonSetupVault";

    public int MaximumEntries => AddonSetupDetails.MaximumEntries;
    public IReadOnlyList<string> DependsOn => [];

    // Restored at the legacy step 460, compared at 500, checked for validity after binding (60).
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of("addonSetupVault");

    public IReadOnlyList<BackupCapRule> CapRules => [new(["addonSetupVault"], AddonSetupDetails.MaximumEntries, WorkspaceBackupLegacy.CapOrder("addonSetupVault"))];

    // The legacy export never reported this section as over a limit: the vault itself cannot hold more than the import accepts.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    // One group of keyed rows, capped by the entry count of the vault. Whether the vault still fits in bytes is the group's block.
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [new(Name, BackupMergeGroupKind.Entries, Cap: AddonSetupDetails.MaximumEntries)];

    // Only a file for the player or a stored backup carries the vault, and never the demo workspace's.
    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        if (context.Audience == BackupAudience.MergeSnapshot || context.IsDemo) return null;
        var vault = await models.GetInstanceById<AddonSetupVault>(context.Workspace.Value).WaitAsync(cancellationToken);
        return From(vault) is { } entries ? JsonSerializer.SerializeToElement(entries, context.Json) : null;
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) =>
        phase == BackupValidationPhase.Typed && !Valid(value.Deserialize<Entry[]>(Reading)!) ? "The file contains invalid or duplicate addon setup entries." : null;

    // The legacy envelope typed this property, and the entry and its details refuse members they do not know.
    public void Bind(JsonElement value, JsonSerializerOptions json) => _ = value.Deserialize<Entry[]>(json);

    // The destination as the protected read of the command holds it; no vault is an absent value.
    public BackupGuarded? Guarded(BackupGuardedReads reads, JsonSerializerOptions json) =>
        new(From(reads.Get<AddonSetupVault>()) is { } held ? JsonSerializer.SerializeToElement(held, json) : null);

    // What the destination holds, once per run, for the byte check and for the validity of the whole vault after the merge.
    public Task<object?> LoadDestination(BackupDestination destination, CancellationToken cancellationToken) =>
        Task.FromResult<object?>(destination.Merging ? From(destination.Guarded.Get<AddonSetupVault>()) ?? [] : Array.Empty<Entry>());

    public bool IsBlocked(string group, BackupPreviewSide side)
    {
        if (side.DestinationIsDemo) return true;
        var live = ((Entry[]?)side.Destination ?? []).ToDictionary(entry => entry.Id);
        if (side.Dependency(Name) is not { ValueKind: JsonValueKind.Array } incoming) return false;
        var additions = incoming.Deserialize<Entry[]>(side.Json)!.Where(entry => !live.ContainsKey(entry.Id)).ToArray();
        return live.Values.Sum(entry => entry.Details.ByteCount) + additions.Sum(entry => entry.Details.ByteCount) > AddonSetupDetails.MaximumVaultBytes;
    }

    // Existing ids are conflicts: merge is add-only and never compares opaque strings, and the row's content is its id, never the vault's content.
    public void Matched(string group, BackupMatchRows rows)
    {
        for (var index = 0; index < rows.Rows.Count; index++)
            if (rows.Rows[index].State != BackupMatchState.New) rows.Mark(index, BackupMatchState.Conflicting);
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. value.Deserialize<Entry[]>(side.Json)!.Select(entry => new BackupEntry(null, entry.Id.ToString("D"), entry.Id.ToString("D"),
            JsonSerializer.SerializeToElement(entry, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var entries = value.Deserialize<Entry[]>(context.Json)!;
        if (entries.Length == 0) return new([], 0, "addonSetupVaultUnavailable") { Summaries = [] };
        var existing = context.Preload as Entry[] ?? [];
        if (!Valid(entries) || !Valid([.. existing, .. entries]))
            return new([], 0, "addonSetupVaultUnavailable") { Refusal = $"The addon setup vault section {Invalid}" };
        return new([.. entries.Select(entry => new EventForEventSourceId(context.Workspace, new AddonSetupRestored(context.Workspace, entry.Id, entry.Details)))],
            0, "addonSetupVaultUnavailable") { Summaries = [new(Name, entries.Length, 0)] };
    }

    // The legacy merge added nothing to the guarded appends here; the vault fits are part of the restore.
    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    static Entry[]? From(AddonSetupVault? vault) => vault?.Entries is { Length: > 0 } entries
        ? [.. entries.OrderBy(entry => entry.Id).Select(entry => new Entry(entry.Id, entry.Details))] : null;

    static bool Valid(Entry[] entries) => entries.Length <= AddonSetupDetails.MaximumEntries &&
        entries.All(entry => entry is { Id: var id } && id != Guid.Empty && entry.Details?.IsValid() == true) &&
        entries.Select(entry => entry.Id).Distinct().Count() == entries.Length && AddonSetupDetails.Fits(entries.Select(entry => entry.Details));

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    sealed record Entry(Guid Id, AddonSetupDetails Details);
}
