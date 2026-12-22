using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Groups.Members;

/// <summary>The member row as shown to the player. The label exists only in the private store and the local screen.</summary>
public record GroupMemberRow(GroupMemberId Id, string Label, long LastUsedAt);


/// <summary>Names the group members that an open split or an active council still needs, so retention keeps their labels.</summary>
public interface IGroupMemberReferences
{
    Task<IReadOnlySet<Guid>> InUse(Guid workspace, CancellationToken token);
}

// This is a deletion-capable private store, not a Chronicle projection or an EF entity. It mirrors PlayersMetStore (ADR 0256, ADR 0360).
public sealed class GroupMembersStore(IConfiguration configuration) : IDisposable
{
    internal const int MaxMembers = 500;
    internal const int MaxLabelLength = 40;
    internal const string ForgottenLabel = "Forgotten member";
    const UnixFileMode DirectoryMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    const string Extension = ".db";
    readonly SemaphoreSlim _gate = new(1, 1);
    readonly string _root = StorageDirectory(configuration);

    static string StorageDirectory(IConfiguration configuration)
    {
        var chronicle = configuration["Storage:ChronicleDatabasePath"];
        var parent = Path.IsPathFullyQualified(chronicle ?? "") ? Path.GetDirectoryName(chronicle!)! : Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "ForeverAtlas");
        if (!Path.IsPathFullyQualified(parent)) throw new IOException("Private group members require an absolute local data directory.");
        return Path.Combine(parent, "group-members");
    }

    // A label is kept for 90 days after its last use unless an open split or council still references it.
    internal static long Cutoff(DateTimeOffset now) => now.AddDays(-90).ToUnixTimeSeconds();

    internal async Task<T> Locked<T>(Func<Task<T>> operation, CancellationToken token)
    {
        using var lease = await Lock(token);
        return await operation();
    }

    internal async Task<IDisposable> Lock(CancellationToken token)
    {
        await _gate.WaitAsync(token);
        return new Lease(_gate);
    }

    sealed class Lease(SemaphoreSlim gate) : IDisposable
    {
        public void Dispose() => gate.Release();
    }

    internal IEnumerable<Guid> Workspaces() => Directory.Exists(_root)
        ? Directory.EnumerateFiles(_root, $"*{Extension}").Select(Path.GetFileNameWithoutExtension)
            .Select(file => Guid.TryParseExact(file, "D", out var id) ? id : Guid.Empty).Where(id => id != Guid.Empty)
        : [];

    internal GroupMemberRow[] Read(Guid workspace, bool includeRetired = true)
    {
        using var db = Open(workspace, SqliteOpenMode.ReadOnly);
        if (db is null) return [];
        // Read-only opens cannot migrate a pre-retirement database. Use one snapshot for the schema check and rows.
        using var snapshot = includeRetired ? null : db.BeginTransaction(deferred: true);
        var excludeRetired = snapshot is not null && HasRetiredTable(db, snapshot);
        using var command = db.CreateCommand();
        command.Transaction = snapshot;
        command.CommandText = !excludeRetired
            ? "SELECT Id, Label, LastUsed FROM Members ORDER BY Label COLLATE NOCASE, Id LIMIT $limit"
            : """
                SELECT Id, Label, LastUsed FROM Members
                WHERE NOT EXISTS (SELECT 1 FROM Retired WHERE Retired.Id = Members.Id)
                ORDER BY Label COLLATE NOCASE, Id LIMIT $limit
                """;
        Bind(command, ("$limit", MaxMembers));
        using var reader = command.ExecuteReader();
        var rows = new List<GroupMemberRow>();
        while (reader.Read()) rows.Add(new(new(Guid.Parse(reader.GetString(0))), reader.GetString(1), reader.GetInt64(2)));
        return [.. rows];
    }

    static bool HasRetiredTable(SqliteConnection db, SqliteTransaction snapshot)
    {
        using var command = db.CreateCommand();
        command.Transaction = snapshot;
        command.CommandText = "SELECT 1 FROM main.sqlite_schema WHERE type IN ('table', 'view') AND name = 'Retired' COLLATE NOCASE";
        return command.ExecuteScalar() is not null;
    }

    /// <summary>Resolves labels for opaque ids. A member that was forgotten or pruned reads as "Forgotten member".</summary>
    internal Dictionary<GroupMemberId, string> Labels(Guid workspace, IEnumerable<GroupMemberId> ids)
    {
        var known = Read(workspace).ToDictionary(row => row.Id, row => row.Label);
        return ids.Distinct().ToDictionary(id => id, id => known.GetValueOrDefault(id, ForgottenLabel));
    }

    /// <summary>
    /// Adds a member and reports whether it was stored. An existing or retired id is left unchanged, so a redelivered
    /// forget or prune can never delete a member added later under the same id.
    /// </summary>
    internal bool Add(Guid workspace, GroupMemberId id, string label, DateTimeOffset now)
    {
        using var db = Open(workspace, SqliteOpenMode.ReadWriteCreate)!;
        if (Count(db) >= MaxMembers && !Exists(db, id)) throw new GroupMembersRequestFailure(GroupMembersRequestFailure.LimitReached);
        var at = now.ToUnixTimeSeconds();
        return Execute(db, """
            INSERT OR IGNORE INTO Members(Id, Label, Created, LastUsed)
            SELECT $id, $label, $at, $at WHERE NOT EXISTS (SELECT 1 FROM Retired WHERE Id = $id)
            """, ("$id", id.Value.ToString("D")), ("$label", label), ("$at", at)) > 0;
    }

    /// <summary>
    /// Records label-free tombstones for members whose forget or prune fact is about to be recorded. Retired ids cannot
    /// be added again; the rows themselves are deleted by the reactor once the fact is committed.
    /// </summary>
    internal int Retire(Guid workspace, IEnumerable<GroupMemberId> ids, DateTimeOffset now)
    {
        using var db = Open(workspace);
        if (db is null) return 0;
        using var transaction = db.BeginTransaction();
        var inserted = 0;
        foreach (var id in ids)
            inserted += Execute(db, "INSERT OR IGNORE INTO Retired(Id, RetiredAt) VALUES ($id, $at)", ("$id", id.Value.ToString("D")), ("$at", now.ToUnixTimeSeconds()));
        transaction.Commit();
        return inserted;
    }

    internal void UndoRetirement(Guid workspace, GroupMemberId id, DateTimeOffset now)
    {
        using var db = Open(workspace);
        if (db is not null)
            Execute(db, "DELETE FROM Retired WHERE Id = $id AND RetiredAt = $at", ("$id", id.Value.ToString("D")), ("$at", now.ToUnixTimeSeconds()));
    }

    /// <summary>
    /// Deletes retired members whose cleanup has not run within a day (for example a quarantined reactor), so a
    /// forgotten label never outlives the request by more than a day.
    /// </summary>
    internal int ReconcileRetired(Guid workspace, DateTimeOffset now)
    {
        using var db = Open(workspace);
        if (db is null) return 0;
        using var command = db.CreateCommand();
        command.CommandText = "SELECT Id FROM Retired WHERE RetiredAt < $cutoff AND Id IN (SELECT Id FROM Members)";
        Bind(command, ("$cutoff", now.AddDays(-1).ToUnixTimeSeconds()));
        var ids = new List<GroupMemberId>();
        using (var reader = command.ExecuteReader())
            while (reader.Read()) ids.Add(new(Guid.Parse(reader.GetString(0))));
        db.Dispose();
        return ids.Count == 0 ? 0 : Forget(workspace, ids);
    }

    /// <summary>Marks members as used by a split or council so retention counts from now.</summary>
    internal void Use(Guid workspace, IEnumerable<GroupMemberId> ids, DateTimeOffset now)
    {
        using var db = Open(workspace);
        if (db is null) return;
        foreach (var id in ids)
            Execute(db, "UPDATE Members SET LastUsed = $at WHERE Id = $id", ("$id", id.Value.ToString("D")), ("$at", now.ToUnixTimeSeconds()));
    }

    /// <summary>The members past retention that no open split or council still references. Nothing is deleted here.</summary>
    internal GroupMemberId[] Expired(Guid workspace, DateTimeOffset now, IReadOnlySet<Guid> inUse)
    {
        using var db = Open(workspace, SqliteOpenMode.ReadOnly);
        if (db is null) return [];
        using var command = db.CreateCommand();
        command.CommandText = "SELECT Id FROM Members WHERE LastUsed < $cutoff ORDER BY Id";
        Bind(command, ("$cutoff", Cutoff(now)));
        using var reader = command.ExecuteReader();
        var ids = new List<GroupMemberId>();
        while (reader.Read()) ids.Add(new(Guid.Parse(reader.GetString(0))));
        return [.. ids.Where(id => !inUse.Contains(id.Value))];
    }

    internal bool Contains(Guid workspace, GroupMemberId id)
    {
        using var db = Open(workspace, SqliteOpenMode.ReadOnly);
        return db is not null && Exists(db, id);
    }

    /// <summary>Securely deletes members after Chronicle recorded the fact. Absent members are ignored, so redelivery is harmless.</summary>
    internal int Forget(Guid workspace, IEnumerable<GroupMemberId> ids)
    {
        using var db = Open(workspace);
        if (db is null) return 0;
        var removed = 0;
        using (var transaction = db.BeginTransaction())
        {
            foreach (var id in ids) removed += Execute(db, "DELETE FROM Members WHERE Id = $id", ("$id", id.Value.ToString("D")));
            transaction.Commit();
        }

        if (removed > 0) Execute(db, "VACUUM");
        return removed;
    }

    internal void DeleteWorkspace(Guid workspace)
    {
        // No pooled connections or WAL. Also remove SQLite sidecars left by an interrupted writer.
        if (!Directory.Exists(_root)) return;
        if (new DirectoryInfo(_root).Attributes.HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("The private group member store must not be a link.");
        foreach (var suffix in new[] { "", "-journal", "-wal", "-shm" }) File.Delete(FileFor(workspace) + suffix);
    }

    DirectoryInfo EnsureDirectory() => OperatingSystem.IsWindows()
        ? Directory.CreateDirectory(_root) : Directory.CreateDirectory(_root, DirectoryMode);

    void CheckLocation(string path, bool readOnly)
    {
        var directory = readOnly ? new DirectoryInfo(_root) : EnsureDirectory();
        if (directory.Attributes.HasFlag(FileAttributes.ReparsePoint) ||
            new FileInfo(path).LinkTarget is not null) throw new IOException("The private group member store must not be a link.");
        if (!readOnly && !OperatingSystem.IsWindows()) File.SetUnixFileMode(_root, DirectoryMode);
    }

    SqliteConnection? Open(Guid workspace, SqliteOpenMode mode = SqliteOpenMode.ReadWrite)
    {
        var path = FileFor(workspace);
        if (mode != SqliteOpenMode.ReadWriteCreate && !File.Exists(path)) return null;
        CheckLocation(path, mode == SqliteOpenMode.ReadOnly);
        var db = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path, Mode = mode, Pooling = false
        }.ToString());
        try
        {
            db.Open();
            if (mode != SqliteOpenMode.ReadOnly) Execute(db, "PRAGMA secure_delete = ON; PRAGMA journal_mode = DELETE;");
            if (mode == SqliteOpenMode.ReadWrite) Execute(db, RetiredTable);
            if (mode == SqliteOpenMode.ReadWriteCreate) Execute(db, """
                CREATE TABLE IF NOT EXISTS Members (
                    Id TEXT PRIMARY KEY, Label TEXT NOT NULL, Created INTEGER NOT NULL, LastUsed INTEGER NOT NULL);
                CREATE INDEX IF NOT EXISTS MemberAge ON Members(LastUsed);
                """ + RetiredTable);
            return db;
        }
        catch
        {
            db.Dispose();
            throw;
        }
    }

    const string RetiredTable = "CREATE TABLE IF NOT EXISTS Retired (Id TEXT PRIMARY KEY, RetiredAt INTEGER NOT NULL);";

    string FileFor(Guid workspace) => Path.Combine(_root, $"{workspace:D}{Extension}");

    static long Count(SqliteConnection db)
    {
        using var command = db.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Members";
        return (long)command.ExecuteScalar()!;
    }

    static bool Exists(SqliteConnection db, GroupMemberId id)
    {
        using var command = db.CreateCommand();
        command.CommandText = "SELECT 1 FROM Members WHERE Id = $id";
        Bind(command, ("$id", id.Value.ToString("D")));
        return command.ExecuteScalar() is not null;
    }

    static int Execute(SqliteConnection db, string sql, params (string Name, object? Value)[] values)
    {
        using var command = db.CreateCommand();
        command.CommandText = sql;
        Bind(command, values);
        return command.ExecuteNonQuery();
    }

    static void Bind(SqliteCommand command, params (string Name, object? Value)[] values)
    {
        foreach (var (name, value) in values) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
    }

    public void Dispose() => _gate.Dispose();
}
