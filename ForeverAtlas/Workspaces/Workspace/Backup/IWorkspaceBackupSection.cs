using System.Text.Json;
using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Workspaces.Workspace.Backup;

/// <summary>A discovered translator for one stable top-level JSON property. Never append while planning:
/// the caller validates every section and the aggregate event budget before committing the batch.</summary>
public interface IWorkspaceBackupSection
{
    string Name { get; }
    Task<JsonElement?> Capture(WorkspaceId workspace, IReadOnlySet<Guid> characterIds, CancellationToken cancellationToken);
    BackupSectionPlan Restore(JsonElement value, WorkspaceId workspace, Func<Guid, CharacterId?> resolveCharacter);
}

/// <summary>Invalid data throws JsonException. Unavailable references are counted, never guessed.</summary>
public record BackupSectionPlan(IReadOnlyList<EventForEventSourceId> Events, int Skipped, string MissingReferenceCode);
