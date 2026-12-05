using System.Security.Cryptography;
using System.Text.Json;
using ForeverAtlas.Workspaces;
using Microsoft.AspNetCore.DataProtection;

namespace ForeverAtlas.Advisor.Chat.Conversations;

// All callers hold AdvisorBoundary's local request gate for the entire operation.
internal sealed class ConversationStore(IDataProtectionProvider protection, TimeProvider clock)
{
    const int WorkspaceLimit = 50;
    const int RecordByteLimit = 160 * 1024;
    const UnixFileMode DirectoryMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    const string Extension = ".protected";
    static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
        Environment.SpecialFolderOption.DoNotVerify), "ForeverAtlas", "advisor-conversations");
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    readonly IDataProtector _protector = protection.CreateProtector("ForeverAtlas.Advisor.Conversations.v1");

    public async Task<bool> Save(WorkspaceId workspace, SavedConversation conversation, CancellationToken token)
    {
        var directory = CreateWorkspaceDirectory(workspace);
        if (Entries(directory).Take(WorkspaceLimit).Count() == WorkspaceLimit) return false;
        await Write(workspace, conversation, replace: false, token);
        return true;
    }

    public async Task<SavedConversationSummary[]> List(WorkspaceId workspace, CancellationToken token)
    {
        if (WorkspaceDirectory(workspace) is not { } directory) return [];
        var items = new List<SavedConversationSummary>();
        foreach (var id in Entries(directory).Take(WorkspaceLimit))
        {
            token.ThrowIfCancellationRequested();
            try
            {
                if (await Read(workspace, directory, id, token) is { } conversation) items.Add(conversation.Summary());
            }
            catch (Exception error) when (IsStorageFailure(error))
            {
                // A lost key or damaged record must not hide the other entries or prevent deletion.
                items.Add(new(id, null, null));
            }
        }
        return [.. items.OrderByDescending(item => item.UpdatedAt).ThenBy(item => item.Id)];
    }

    public Task<SavedConversation?> Get(WorkspaceId workspace, Guid id, CancellationToken token) =>
        WorkspaceDirectory(workspace) is { } directory ? Read(workspace, directory, id, token) : Task.FromResult<SavedConversation?>(null);

    public async Task<SavedConversationSummary?> Rename(WorkspaceId workspace, Guid id, string title, CancellationToken token)
    {
        if (await Get(workspace, id, token) is not { } original) return null;
        var updated = original with { Title = title, UpdatedAt = clock.GetUtcNow() };
        await Write(workspace, updated, replace: true, token);
        return updated.Summary();
    }

    public void Delete(WorkspaceId workspace, Guid id)
    {
        if (WorkspaceDirectory(workspace) is { } directory) File.Delete(PathFor(directory, id));
    }

    public static bool IsStorageFailure(Exception error) => error is IOException or UnauthorizedAccessException or CryptographicException or JsonException;

    async Task<SavedConversation?> Read(WorkspaceId workspace, string directory, Guid id, CancellationToken token)
    {
        var path = PathFor(directory, id);
        try
        {
            if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) throw new IOException();
            await using var file = File.OpenRead(path);
            var length = file.Length;
            if (length is <= 0 or > RecordByteLimit) throw new IOException();
            var data = new byte[(int)length];
            await file.ReadExactlyAsync(data, token);
            var conversation = JsonSerializer.Deserialize<SavedConversation>(Protector(workspace, id).Unprotect(data), Json);
            return conversation is not null && conversation.Id == id ? conversation : throw new JsonException();
        }
        catch (FileNotFoundException) { return null; }
    }

    async Task Write(WorkspaceId workspace, SavedConversation conversation, bool replace, CancellationToken token)
    {
        var data = Protector(workspace, conversation.Id).Protect(JsonSerializer.SerializeToUtf8Bytes(conversation, Json));
        if (data.Length > RecordByteLimit) throw new IOException();
        var directory = WorkspacePath(workspace);
        var temporary = Path.Combine(directory, $"{Guid.NewGuid():N}.tmp");
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None, Options = FileOptions.Asynchronous };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        try
        {
            await using (var file = new FileStream(temporary, options)) await file.WriteAsync(data, token);
            token.ThrowIfCancellationRequested();
            File.Move(temporary, PathFor(directory, conversation.Id), replace);
        }
        finally { File.Delete(temporary); }
    }

    IDataProtector Protector(WorkspaceId workspace, Guid id) =>
        _protector.CreateProtector(workspace.Value.ToString("N")).CreateProtector(id.ToString("N"));

    static IEnumerable<Guid> Entries(string directory)
    {
        foreach (var path in Directory.EnumerateFiles(directory, $"*{Extension}"))
            if (Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "N", out var id)) yield return id;
    }

    static string WorkspacePath(WorkspaceId workspace)
    {
        if (!Path.IsPathFullyQualified(Root)) throw new IOException();
        return Path.Combine(Root, workspace.Value.ToString("N"));
    }

    static string? WorkspaceDirectory(WorkspaceId workspace)
    {
        var directory = WorkspacePath(workspace);
        try
        {
            RequirePrivateDirectory(Root);
            RequirePrivateDirectory(directory);
            return directory;
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    static string CreateWorkspaceDirectory(WorkspaceId workspace)
    {
        var directory = WorkspacePath(workspace);
        CreatePrivateDirectory(Root);
        CreatePrivateDirectory(directory);
        return directory;
    }

    static void CreatePrivateDirectory(string path)
    {
        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(path);
        else Directory.CreateDirectory(path, DirectoryMode);
        RequirePrivateDirectory(path);
    }

    static void RequirePrivateDirectory(string path)
    {
        var attributes = File.GetAttributes(path);
        if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != FileAttributes.Directory) throw new IOException();
        if (!OperatingSystem.IsWindows() && (File.GetUnixFileMode(path) & ~DirectoryMode) != 0) throw new IOException();
    }

    static string PathFor(string directory, Guid id) => Path.Combine(directory, $"{id:N}{Extension}");
}
