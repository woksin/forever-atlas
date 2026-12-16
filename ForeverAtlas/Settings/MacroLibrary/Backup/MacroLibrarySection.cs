using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Settings.MacroLibrary.Reporting;
using ForeverAtlas.Settings.MacroLibrary.Viewing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Settings.MacroLibrary.Backup;

/// <summary>Round-trips the retained histories in a private workspace export or stored backup, not a merge.</summary>
[Scoped]
public sealed class MacroLibrarySection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "The file contains invalid, duplicate, or oversized macro library histories.";
    static readonly JsonSerializerOptions ValidationJson = new(JsonSerializerOptions.Web)
    {
        Converters = { new JsonStringEnumConverter<MacroCacheStatus>(JsonNamingPolicy.CamelCase) },
    };

    public string Name => "macroLibrary";
    public int MaximumEntries => MacroLibraryReport.MaximumSources;
    public IReadOnlyList<string> DependsOn => [];
    public WorkspaceBackupPosition Position => new(Restore: 610, Compare: -1, Shape: 1020, NotMerged: 150);
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        if (context.Audience == BackupAudience.MergeSnapshot || context.IsDemo) return null;
        var history = await models.GetInstanceById<MacroLibraryHistory>(context.Workspace.Value).WaitAsync(cancellationToken);
        var sources = history?.Sources.Where(source => source.Source.IsAccount || context.SelectedCharacterIds.Contains(source.Source.Id))
            .OrderBy(source => source.Source.IsAccount).ThenBy(source => source.Source.Id).ToArray();
        return sources is { Length: > 0 } ? JsonSerializer.SerializeToElement(sources, context.Json) : null;
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) =>
        value.ValueKind == JsonValueKind.Null || ReadHistories(value, ValidationJson) is not null ? null : Invalid;

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<MacroSourceHistory>());

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (context.IsMerge) return new([], 0, string.Empty) { Summaries = [] };
        if (ReadHistories(value, context.Json) is not { } histories) return Refused(Invalid);
        var eventCount = histories.Sum(history => history.Versions.Length);
        if (context.CheckEventBudget(eventCount) is { } refusal) return Refused(refusal);

        var restored = new Dictionary<MacroSourceKey, MacroLibraryVersion[]>();
        foreach (var history in histories)
        {
            if (MapSource(history.Source, context) is not { } source)
                return Refused("A macro library character does not belong to this backup.");
            if (!restored.TryAdd(source, history.Versions)) return Refused(Invalid);
        }
        var events = restored.SelectMany(pair => pair.Value.Reverse().Select(version =>
            new EventForEventSourceId(context.Workspace, new MacroLibraryObserved(pair.Key, version)))).ToArray();
        return new(events, 0, string.Empty) { Summaries = eventCount == 0 ? [] : [new(Name, eventCount, 0)] };
    }

    static MacroSourceKey? MapSource(MacroSourceKey source, BackupRestoreContext context) => source.IsAccount ? source :
        context.Entered(source.Id) is { } character ? source with { Id = character.Value } : null;

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    MacroSourceHistory[]? ReadHistories(JsonElement value, JsonSerializerOptions json)
    {
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() > MaximumEntries) return null;
        try
        {
            var histories = value.Deserialize<MacroSourceHistory[]>(json);
            return histories is not null && histories.All(IsValid) && histories.DistinctBy(history => history.Source).Count() == histories.Length
                ? histories : null;
        }
        catch (JsonException) { return null; }
    }

    static bool IsValid(MacroSourceHistory? history) => history is { Source.Id: var id, Versions.Length: > 0 and <= MacroLibraryReport.MaximumVersionsPerSource } &&
        id != Guid.Empty && history.Versions.All(version => version is not null && version.IsValid()) &&
        history.Versions.Zip(history.Versions.Skip(1)).All(pair => pair.First.ContentHash != pair.Second.ContentHash);

    static BackupSectionPlan Refused(string reason) => new([], 0, string.Empty) { Refusal = reason };
}
