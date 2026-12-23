using ForeverAtlas.Diagnostics.Logging;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.ReadModels;
using Cratis.Chronicle.Reactors;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Groups.Council;

internal record StoredProfile(GroupMemberId MemberId, long ImportedAt, DateOnly ValidUntil, bool AssumedValidity, string Contents)
{
    internal const int RetentionDays = 30;
    internal bool Expired(DateOnly today) => today > ValidUntil;
    internal bool PastRetention(DateOnly today) => today.DayNumber - ValidUntil.DayNumber > RetentionDays;
    public override string ToString() => nameof(StoredProfile);
}

// A local group store, not a read model. All callers share the group-member lock, including erasure and retention.
public sealed class ProfileStore(IConfiguration configuration, CouncilProfileChanges changes)
{
    const UnixFileMode DirectoryMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    readonly string _root = DirectoryFor(configuration);

    internal IEnumerable<Guid> Workspaces() => Directory.Exists(_root)
        ? Directory.EnumerateFiles(_root, "*.db").Select(Path.GetFileNameWithoutExtension)
            .Select(name => Guid.TryParseExact(name, "D", out var id) ? id : Guid.Empty).Where(id => id != Guid.Empty)
        : [];

    internal StoredProfile[] Read(Guid workspace, GroupMemberId? member = null, bool withContents = true) => Access(workspace, SqliteOpenMode.ReadOnly, db =>
    {
        if (db is null) return [];
        using var command = Statement(db, """
            SELECT Member, ImportedAt, ValidUntil, AssumedValidity, CASE WHEN $contents THEN Contents ELSE '' END
            FROM Profiles WHERE $member IS NULL OR Member = $member
            """, ("$member", member?.Value.ToString("D")), ("$contents", withContents));
        using var reader = command.ExecuteReader();
        var rows = new List<StoredProfile>();
        while (reader.Read()) rows.Add(new(new(Guid.Parse(reader.GetString(0))), reader.GetInt64(1),
            DateOnly.FromDayNumber(reader.GetInt32(2)), reader.GetBoolean(3), reader.GetString(4)));
        return rows.ToArray();
    });

    internal void Save(Guid workspace, params StoredProfile[] rows)
    {
        if (Write(workspace, rows)) changes.Publish(workspace);
    }

    internal void Forget(Guid workspace, IEnumerable<GroupMemberId> members)
    {
        if (Remove(workspace, members)) changes.Publish(workspace);
    }

    internal bool Erase(Guid workspace)
    {
        var erased = DeleteFiles(workspace);
        changes.Publish(workspace);
        return erased;
    }

    bool Write(Guid workspace, StoredProfile[] rows) => Access(workspace, SqliteOpenMode.ReadWriteCreate, db =>
    {
        using var transaction = db!.BeginTransaction();
        foreach (var row in rows)
        {
            using var command = Statement(db, "INSERT OR REPLACE INTO Profiles VALUES ($member, $imported, $valid, $assumed, $contents)",
                ("$member", row.MemberId.Value.ToString("D")), ("$imported", row.ImportedAt), ("$valid", row.ValidUntil.DayNumber),
                ("$assumed", row.AssumedValidity), ("$contents", row.Contents));
            command.Transaction = transaction;
            command.ExecuteNonQuery();
        }
        transaction.Commit();
        return rows.Length > 0;
    });

    bool Remove(Guid workspace, IEnumerable<GroupMemberId> members) => Access(workspace, SqliteOpenMode.ReadWrite, db =>
    {
        if (db is null) return false;
        var removed = 0;
        using var transaction = db.BeginTransaction();
        foreach (var member in members)
        {
            using var command = Statement(db, "DELETE FROM Profiles WHERE Member = $member", ("$member", member.Value.ToString("D")));
            command.Transaction = transaction;
            removed += command.ExecuteNonQuery();
        }
        transaction.Commit();
        return removed > 0;
    });

    bool DeleteFiles(Guid workspace) => Redacted(() =>
    {
        if (!Directory.Exists(_root)) return true;
        CheckDirectory();
        var path = FileFor(workspace);
        var paths = new[] { path, path + "-journal", path + "-wal", path + "-shm" };
        foreach (var file in paths) File.Delete(file);
        return paths.All(file => !File.Exists(file));
    });

    T Access<T>(Guid workspace, SqliteOpenMode mode, Func<SqliteConnection?, T> action) => Redacted(() =>
    {
        var path = FileFor(workspace);
        if (mode != SqliteOpenMode.ReadWriteCreate && !File.Exists(path)) return action(null);
        if (mode == SqliteOpenMode.ReadWriteCreate) EnsureDirectory();
        CheckDirectory();
        if (new FileInfo(path).LinkTarget is not null) throw new IOException();
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false }.ToString());
        db.Open();
        if (mode != SqliteOpenMode.ReadOnly) SecureWrites(db, path);
        return action(db);
    });

    static void SecureWrites(SqliteConnection db, string path)
    {
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        using var command = Statement(db, """
            PRAGMA secure_delete = ON; PRAGMA journal_mode = DELETE;
            CREATE TABLE IF NOT EXISTS Profiles (Member TEXT PRIMARY KEY, ImportedAt INTEGER NOT NULL,
                ValidUntil INTEGER NOT NULL, AssumedValidity INTEGER NOT NULL, Contents TEXT NOT NULL);
            """);
        command.ExecuteNonQuery();
    }

    void EnsureDirectory()
    {
        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(_root);
        else
        {
            Directory.CreateDirectory(_root, DirectoryMode);
            CheckDirectory();
            File.SetUnixFileMode(_root, DirectoryMode);
        }
    }

    void CheckDirectory()
    {
        if (new DirectoryInfo(_root).Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new IOException();
    }

    string FileFor(Guid workspace) => Path.Combine(_root, $"{workspace:D}.db");

    static T Redacted<T>(Func<T> work)
    {
        try { return work(); }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            throw new CouncilProfileStorageFailure();
        }
    }

    static SqliteCommand Statement(SqliteConnection db, string sql, params (string Key, object? Value)[] parameters)
    {
        var command = db.CreateCommand();
        command.CommandText = sql;
        foreach (var (key, value) in parameters) command.Parameters.AddWithValue(key, value ?? DBNull.Value);
        return command;
    }

    static string DirectoryFor(IConfiguration configuration)
    {
        var chronicle = configuration["Storage:ChronicleDatabasePath"];
        var parent = Path.IsPathFullyQualified(chronicle ?? "") ? Path.GetDirectoryName(chronicle!)! :
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "ForeverAtlas");
        if (!Path.IsPathFullyQualified(parent)) throw new IOException("Private council profiles require an absolute local data directory.");
        return Path.Combine(parent, "group-council-profiles");
    }
}

internal sealed class CouncilProfileStorageFailure() : IOException("Private council profile storage is unavailable.");

[Reactor("maintain-private-council-profiles")]
[StartAtTail]
internal sealed class CouncilProfileCleanup(GroupMembersStore members, ProfileStore store) : IReactor
{
    [OnceOnly]
    public Task Deleted(WorkspaceDeleted deleted, EventContext context) => members.Locked(() =>
    {
        if (Guid.TryParse(context.EventSourceId.Value, out var workspace) && workspace != Guid.Empty && !store.Erase(workspace))
            throw new CouncilProfileStorageFailure();
        return Task.FromResult(true);
    }, CancellationToken.None);
}

internal sealed class CouncilProfileRetention(GroupMembersStore members, ProfileStore store, IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<CouncilProfileRetention> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var interval = new PeriodicTimer(TimeSpan.FromHours(1), clock);
        do
        {
            try
            {
                foreach (var workspace in store.Workspaces())
                {
                    try { if (!await Maintain(workspace, stoppingToken)) Warn(); }
                    catch (Exception) when (!stoppingToken.IsCancellationRequested) { Warn(); }
                }
            }
            catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error)) { Warn(); }
        } while (await interval.WaitForNextTickAsync(stoppingToken));
    }

    Task<bool> Maintain(Guid workspace, CancellationToken token) => members.Locked(async () =>
    {
        await using var scope = scopes.CreateAsyncScope();
        var contents = await GroupMembersWorkspaces.Committed(workspace, scope.ServiceProvider.GetRequiredService<IReadModels>(), token);
        if (contents is { IsDeleted: true } or { IsDemo: true }) return store.Erase(workspace);
        if (contents?.Id.Value != workspace) return true;
        var now = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var known = members.Read(workspace).Select(row => row.Id).ToHashSet();
        var expired = store.Read(workspace, withContents: false).Where(row => row.PastRetention(now) || !known.Contains(row.MemberId));
        store.Forget(workspace, expired.Select(row => row.MemberId));
        return true;
    }, token);

    void Warn() => ReviewedDiagnostic.Log(logger, LogLevel.Warning, "Private council profile cleanup could not complete.");
}

internal sealed class ActiveCouncilMembers(ProfileStore profiles, TimeProvider clock) : IGroupMemberReferences
{
    public Task<IReadOnlySet<Guid>> InUse(Guid workspace, CancellationToken token)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var active = profiles.Read(workspace, withContents: false).Where(row => !row.Expired(today));
        return Task.FromResult<IReadOnlySet<Guid>>(active.Select(row => row.MemberId.Value).ToHashSet());
    }
}

public interface ICouncilProfileCommand;

internal sealed class CouncilProfileCommandScope : IAsyncCommandExecutionScope, ICommandInvocationExecutionScope, ICommandOperationExecutionScope
{
    const string LeaseKey = "ForeverAtlas.Council.ProfileStoreLease";

    public bool IsCommitParticipant => false;
    public CommandCommitDisposition GetCommitDisposition(CommandContext context) => CommandCommitDisposition.NoCommit;
    public void Begin(CommandContext context) { }
    public Task Complete(CommandContext context, CommandResult result) => Task.CompletedTask;

    public async Task BeginAsync(CommandContext context)
    {
        if (context.Command is ICouncilProfileCommand && context.ServiceProvider is { } services)
            context.Values[LeaseKey] = await services.GetRequiredService<GroupMembersStore>().Lock(context.CancellationToken);
    }

    public void End(CommandContext context)
    {
        if (context.Values.Remove(LeaseKey, out var lease)) (lease as IDisposable)?.Dispose();
    }
}

internal static class CouncilProfileInput
{
    internal static bool Active(WorkspaceContents? contents, WorkspaceId id) =>
        id is not null && id != WorkspaceId.NotSet && contents is { IsDeleted: false, IsDemo: false } && contents.Id == id;

    internal static ValidationResult Inactive() => ValidationResult.Error("Choose an active workspace.", ["WorkspaceId"]);
}
