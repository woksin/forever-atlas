using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Backup;

/// <summary>Scoped translator for a stable JSON property. Capture must not truncate. Preview and
/// merge use the same entries and the same restore plan; only the caller appends after all guards pass.</summary>
public interface IWorkspaceBackupSection
{
    /// <summary>The stable JSON property name, unique ignoring case across built-in and discovered sections.</summary>
    string Name { get; }
    int MaximumEntries { get; }

    /// <summary>Names of built-in or discovered sections, matched ignoring case. These do not reorder built-in processing.</summary>
    IReadOnlyList<string> DependsOn { get; }

    /// <summary>Where the section runs in each phase, copied from the legacy step it replaces.</summary>
    WorkspaceBackupPosition Position { get; }

    /// <summary>Size caps checked before anything else of the file is read. The default is one cap on the section's own array, last in
    /// the cap order; a section whose refusal text must stay generic, or that has nested limits, overrides it.</summary>
    IReadOnlyList<BackupCapRule> CapRules => [new([Name], MaximumEntries, int.MaxValue)];

    /// <summary>The captured value's parts that hold more than an import accepts. The default is the array length against <see cref="MaximumEntries"/>.</summary>
    IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) =>
        captured.ValueKind == JsonValueKind.Array && captured.GetArrayLength() > MaximumEntries
            ? [new ExportOverLimit(Name, captured.GetArrayLength(), MaximumEntries)]
            : [];

    /// <summary>The over-limit parts of what capture returned, called whether or not capture produced a payload, so a limit that does not depend on
    /// the written value is still reported. The default checks a written value only.</summary>
    IEnumerable<ExportOverLimit> OverLimits(JsonElement? captured, BackupCaptureContext context) =>
        captured is { } value ? OverLimits(value) : [];

    /// <summary>Capture against the backup's selected character identities, including retired characters.</summary>
    Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken);

    /// <summary>The refusal text for a value that is not something Forever Atlas would have exported, or null when it is valid.</summary>
    string? Validate(JsonElement value, BackupValidationPhase phase);

    /// <summary>Binds the value the way the legacy deserialization of the file did; throw to refuse the file as unreadable. Runs after the raw shape
    /// checks and before the typed checks, and only for a value that is not an explicit JSON null.</summary>
    void Bind(JsonElement value, JsonSerializerOptions json) { }

    /// <summary>The destination value of a merge as the protected reads of the command hold it, or null to keep the advisory snapshot.</summary>
    BackupGuarded? Guarded(BackupGuardedReads reads, JsonSerializerOptions json) => null;

    /// <summary>Reads what the section needs from the destination before a restore, for a new import or a merge. Passed back as <see cref="BackupRestoreContext.Preload"/>.</summary>
    Task<object?> LoadDestination(BackupDestination destination, CancellationToken cancellationToken) => Task.FromResult<object?>(null);

    /// <summary>Called with the comparison of a merge group's rows, inside the central match step, so the section can mark rows it treats specially.</summary>
    void Matched(string group, BackupMatchRows rows) { }

    /// <summary>The merge choices of the section. The default is one group of keyed rows named like the section.</summary>
    IReadOnlyList<BackupMergeGroup> MergeGroups => [new(Name, BackupMergeGroupKind.Entries)];

    /// <summary>Whether the group cannot be merged given the side, for example a goal whose linked gold goal is left out.</summary>
    bool IsBlocked(string group, BackupPreviewSide side) => false;

    BackupEntry[] Preview(JsonElement value, BackupPreviewSide side);
    JsonElement Merge(IEnumerable<BackupEntry> selected);
    BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context);

    /// <summary>Check the section's planned additions before appending, or return the reason to preview again.</summary>
    /// <param name="previewedLive">The section's JSON in the destination as the preview read it; null when the destination had none.</param>
    Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken);
}

internal static class WorkspaceMergeChecks
{
    internal static async Task<TDecision> Execute<TDecision>(ICommandPipeline pipeline, object command, CancellationToken cancellationToken)
    {
        // Refuse only when the selected merge reaches a check that used to acquire a protected read.
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }

        var check = await pipeline.Execute(command, cancellationToken);
        if (!check.IsSuccess)
            throw new WorkspaceMergeCheckFailed(check);
        if (check.ResponsePayload is not TDecision decision)
            throw new InvalidOperationException("The workspace merge check did not return a decision.");
        return decision;
    }
}

internal sealed class WorkspaceMergeCheckFailed(CommandResult result) : Exception("The workspace merge check failed.")
{
    public CommandResult Result { get; } = result;
}

/// <summary>Character is null for workspace-wide rows. Key distinguishes rows of the same owner;
/// content compares values independently of the source character's installation-local ID.
/// Group names the merge group of a section that has several (null means the section's name); Units is the capacity the row takes.</summary>
public record BackupEntry(Guid? Character, string Key, string Content, JsonElement Value, string? Group = null, int Units = 1);

/// <summary>What a restore planned. Skipped and MissingReferenceCode are the legacy single warning; Warnings adds more by code and count.
/// Published is the string map later sections that depend on this one may read.</summary>
public record BackupSectionPlan(IReadOnlyList<EventForEventSourceId> Events, int Skipped, string MissingReferenceCode)
{
    /// <summary>Further warnings, code to count.</summary>
    public IReadOnlyDictionary<string, int> Warnings { get; init; } = new Dictionary<string, int>();

    /// <summary>The refusal text that stops the whole import, or null.</summary>
    public string? Refusal { get; init; }

    /// <summary>The string map this section publishes to the sections that depend on it.</summary>
    public IReadOnlyDictionary<string, string> Published { get; init; } = new Dictionary<string, string>();

    /// <summary>The restore summary rows the section reports itself, or null for the legacy single row. Each row names the section or one of its
    /// merge groups; Restored and Skipped are logical row counts, not event counts, and Skipped may be above zero. Zero rows is allowed.
    /// A section that reports rows owns its warnings entirely: <see cref="Skipped"/> and <see cref="MissingReferenceCode"/> are ignored, and only
    /// <see cref="Warnings"/> (several codes, each with its per-row count; a skip may have no warning) is added.</summary>
    public IReadOnlyList<BackupSectionSummary>? Summaries { get; init; }
}

/// <summary>One restore summary row a section reports itself.</summary>
public record BackupSectionSummary(string Section, int Restored, int Skipped);
