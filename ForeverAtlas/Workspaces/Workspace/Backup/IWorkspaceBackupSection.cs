using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Workspaces.Workspace.Backup;

/// <summary>Scoped translator for a stable JSON property. Capture must not truncate. Preview and
/// merge use the same entries and the same restore plan; only the caller appends after all guards pass.</summary>
public interface IWorkspaceBackupSection
{
    string Name { get; }
    int MaximumEntries { get; }
    IReadOnlyList<string> DependsOn { get; }
    Task<JsonElement?> Capture(WorkspaceId workspace, IReadOnlySet<Guid> characterIds, CancellationToken cancellationToken);
    void Validate(JsonElement value);
    BackupEntry[] Preview(JsonElement value);
    JsonElement Merge(IEnumerable<BackupEntry> selected);
    BackupSectionPlan Restore(JsonElement value, WorkspaceId workspace, Func<Guid, CharacterId?> resolveCharacter);
    Task<bool> CanAppendMerge(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents, IDecisionReads reads);
}

/// <summary>Character is null for workspace-wide rows. Key distinguishes rows of the same owner;
/// content compares values independently of the source character's installation-local ID.</summary>
public record BackupEntry(Guid? Character, string Key, string Content, JsonElement Value);
public record BackupSectionPlan(IReadOnlyList<EventForEventSourceId> Events, int Skipped, string MissingReferenceCode);
