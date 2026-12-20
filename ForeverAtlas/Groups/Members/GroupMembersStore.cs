using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Groups.Members;

/// <summary>The member row as shown to the player. The label exists only in the private store and the local screen.</summary>
public record GroupMemberRow(GroupMemberId Id, string Label, long LastUsedAt);

/// <summary>A label-free fact that Chronicle has not confirmed yet: a forgotten member, or a pruned count when there is no member.</summary>
internal record PendingFact(long Id, GroupMemberId? MemberId, int RemovedCount, DateTimeOffset At);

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

    internal GroupMemberRow[] Read(Guid workspace)
    {
        using var db = Open(workspace, SqliteOpenMode.ReadOnly);
        if (db is null) return [];
        using var command = db.CreateCommand();
        command.CommandText = "SELECT Id, Label, LastUsed FROM Members ORDER BY Label COLLATE NOCASE, Id LIMIT $limit";
        Bind(command, ("$limit", MaxMembers));
        using var reader = command.ExecuteReader();
        var rows = new List<GroupMemberRow>();
        while (reader.Read()) rows.Add(new(new(Guid.Parse(reader.GetString(0))), reader.GetString(1), reader.GetInt64(2)));
        return [.. rows];
    }

    /// <summary>Resolves labels for opaque ids. A member that was forgotten or pruned reads as "Forgotten member".</summary>
    internal Dictionary<GroupMemberId, string> Labels(Guid workspace, IEnumerable<GroupMemberId> ids)
    {
        var known = Read(workspace).ToDictionary(row => row.Id, row => row.Label);
        return ids.Distinct().ToDictionary(id => id, id => known.GetValueOrDefault(id, ForgottenLabel));
    }

    /// <summary>Adds a member and reports whether it was stored. An existing id is left unchanged.</summary>
    internal bool Add(Guid workspace, GroupMemberId id, string label, DateTimeOffset now)
    {
        using var db = Open(workspace, SqliteOpenMode.ReadWriteCreate)!;
        if (Count(db) >= MaxMembers && !Exists(db, id)) throw new GroupMembersRequestFailure(GroupMembersRequestFailure.LimitReached);
        var at = now.ToUnixTimeSeconds();
        return Execute(db, "INSERT OR IGNORE INTO Members(Id, Label, Created, LastUsed) VALUES ($id, $label, $at, $at)",
            ("$id", id.Value.ToString("D")), ("$label", label), ("$at", at)) > 0;
    }

    /// <summary>Marks members as used by a split or council so retention counts from now.</summary>
    internal void Use(Guid workspace, IEnumerable<GroupMemberId> ids, DateTimeOffset now)
    {
        using var db = Open(workspace);
        if (db is null) return;
        foreach (var id in ids)
            Execute(db, "UPDATE Members SET LastUsed = $at WHERE Id = $id", ("$id", id.Value.ToString("D")), ("$at", now.ToUnixTimeSeconds()));
    }

    internal int Prune(Guid workspace, DateTimeOffset now, IReadOnlySet<Guid> inUse)
    {
        using var db = Open(workspace);
        if (db is null) return 0;
        var stale = new List<string>();
        using (var command = db.CreateCommand())
        {
            command.CommandText = "SELECT Id FROM Members WHERE LastUsed < $cutoff";
            Bind(command, ("$cutoff", Cutoff(now)));
            using var reader = command.ExecuteReader();
            while (reader.Read()) stale.Add(reader.GetString(0));
        }

        var removed = 0;
        using (var transaction = db.BeginTransaction())
        {
            foreach (var id in stale.Where(id => !inUse.Contains(Guid.Parse(id))))
                removed += Execute(db, "DELETE FROM Members WHERE Id = $id", ("$id", id));
            if (removed > 0)
                Execute(db, "INSERT INTO PendingFacts(MemberId, RemovedCount, At) VALUES (NULL, $count, $at)",
                    ("$count", removed), ("$at", now.ToUnixTimeSeconds()));
            transaction.Commit();
        }

        if (removed > 0) Execute(db, "VACUUM");
        return removed;
    }

    /// <summary>Forgets a member and records, in the same transaction, the fact Chronicle still has to hear about.</summary>
    internal (int Removed, long? Pending) Forget(Guid workspace, GroupMemberId id, DateTimeOffset now)
    {
        using var db = Open(workspace);
        if (db is null) return (0, null);
        long? pending = null;
        int removed;
        using (var transaction = db.BeginTransaction())
        {
            removed = Execute(db, "DELETE FROM Members WHERE Id = $id", ("$id", id.Value.ToString("D")));
            if (removed > 0)
            {
                Execute(db, "INSERT INTO PendingFacts(MemberId, RemovedCount, At) VALUES ($id, 1, $at)",
                    ("$id", id.Value.ToString("D")), ("$at", now.ToUnixTimeSeconds()));
                using var last = db.CreateCommand();
                last.CommandText = "SELECT last_insert_rowid()";
                pending = (long)last.ExecuteScalar()!;
            }

            transaction.Commit();
        }

        if (removed > 0) Execute(db, "VACUUM");
        return (removed, pending);
    }

    internal PendingFact[] Pending(Guid workspace)
    {
        using var db = Open(workspace, SqliteOpenMode.ReadOnly);
        if (db is null) return [];
        using var command = db.CreateCommand();
        command.CommandText = "SELECT Id, MemberId, RemovedCount, At FROM PendingFacts ORDER BY Id";
        using var reader = command.ExecuteReader();
        var facts = new List<PendingFact>();
        while (reader.Read())
            facts.Add(new(reader.GetInt64(0), reader.IsDBNull(1) ? null : new GroupMemberId(Guid.Parse(reader.GetString(1))),
                (int)reader.GetInt64(2), DateTimeOffset.FromUnixTimeSeconds(reader.GetInt64(3))));
        return [.. facts];
    }

    internal void Delivered(Guid workspace, long pending)
    {
        using var db = Open(workspace);
        if (db is not null) Execute(db, "DELETE FROM PendingFacts WHERE Id = $id", ("$id", pending));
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
            if (mode == SqliteOpenMode.ReadWriteCreate) Execute(db, """
                CREATE TABLE IF NOT EXISTS Members (
                    Id TEXT PRIMARY KEY, Label TEXT NOT NULL, Created INTEGER NOT NULL, LastUsed INTEGER NOT NULL);
                CREATE INDEX IF NOT EXISTS MemberAge ON Members(LastUsed);
                -- A label-free fact owed to Chronicle. It is written in the same transaction as the deletion it describes.
                CREATE TABLE IF NOT EXISTS PendingFacts (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT, MemberId TEXT NULL, RemovedCount INTEGER NOT NULL, At INTEGER NOT NULL);
                """);
            return db;
        }
        catch
        {
            db.Dispose();
            throw;
        }
    }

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
