using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Workspaces.PlayersMet;

// This is a deletion-capable read store, not a Chronicle projection or an EF entity.
public sealed class PlayersMetStore(IConfiguration configuration) : IDisposable
{
    internal const int PageSize = 100;
    const UnixFileMode DirectoryMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    const string Extension = ".db";
    readonly SemaphoreSlim _gate = new(1, 1);
    readonly string _root = StorageDirectory(configuration);

    static string StorageDirectory(IConfiguration configuration)
    {
        var chronicle = configuration["Storage:ChronicleDatabasePath"];
        var parent = Path.IsPathFullyQualified(chronicle ?? "") ? Path.GetDirectoryName(chronicle!)! : Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "ForeverAtlas");
        if (!Path.IsPathFullyQualified(parent)) throw new IOException("Private history requires an absolute local data directory.");
        return Path.Combine(parent, "players-met");
    }

    internal static long Cutoff(DateTimeOffset now) => now.AddDays(-30).ToUnixTimeSeconds();

    // All state/consent checks for this store run inside the same gate as local writes and deletes.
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

    internal PlayersMetRow[] Read(Guid workspace, long cutoff, int page)
    {
        using var db = Open(workspace, SqliteOpenMode.ReadOnly);
        if (db is null) return [];
        using var command = db.CreateCommand();
        command.CommandText = """
            SELECT Id, Name, Realm, Class, Level, Place, Joined, LeftAt FROM Encounters
            WHERE Joined >= $cutoff ORDER BY Joined DESC, Id DESC LIMIT $limit OFFSET $offset
            """;
        Bind(command, ("$cutoff", cutoff), ("$limit", PageSize + 1), ("$offset", page * PageSize));
        using var reader = command.ExecuteReader();
        var rows = new List<PlayersMetRow>();
        while (reader.Read())
            rows.Add(new(reader.GetInt64(0), new(reader.GetString(1), reader.GetString(2), OptionalText(reader, 3),
                reader.IsDBNull(4) ? null : reader.GetInt32(4), OptionalText(reader, 5), reader.GetInt64(6),
                reader.IsDBNull(7) ? null : reader.GetInt64(7))));
        return [.. rows];
    }

    internal int Import(Guid workspace, GroupEncounter[] encounters, long after, DateTimeOffset now)
    {
        var latest = now.ToUnixTimeSeconds();
        var cutoff = Cutoff(now);
        var eligible = encounters.Where(row => row.JoinedAt > after && row.JoinedAt >= cutoff && row.JoinedAt <= latest &&
            (row.LeftAt is null || row.LeftAt <= latest)).ToArray();
        using var db = Open(workspace, eligible.Length > 0 ? SqliteOpenMode.ReadWriteCreate : SqliteOpenMode.ReadWrite);
        if (db is null) return 0;
        if (eligible.Length > 0) Write(db, eligible);
        return Remove(db, "DELETE FROM Encounters WHERE Joined < $cutoff", ("$cutoff", cutoff));
    }

    static void Write(SqliteConnection db, GroupEncounter[] encounters)
    {
        using var transaction = db.BeginTransaction();
        using var command = db.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO Encounters(Person, Name, Realm, Class, Level, Place, Joined, LeftAt)
            VALUES ($person, $name, $realm, $class, $level, $place, $joined, $left)
            ON CONFLICT(Person, Joined) DO UPDATE SET LeftAt = excluded.LeftAt,
                Class = coalesce(excluded.Class, Encounters.Class), Level = coalesce(excluded.Level, Encounters.Level),
                Place = coalesce(excluded.Place, Encounters.Place)
            WHERE excluded.LeftAt IS NOT NULL AND (Encounters.LeftAt IS NULL OR excluded.LeftAt > Encounters.LeftAt)
            """;
        foreach (var row in encounters)
        {
            command.Parameters.Clear();
            Bind(command, ("$person", $"{row.Name.ToUpperInvariant()}\u001f{row.Realm.ToUpperInvariant()}"), ("$name", row.Name),
                ("$realm", row.Realm), ("$class", row.Class), ("$level", row.Level), ("$place", row.Place), ("$joined", row.JoinedAt), ("$left", row.LeftAt));
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    internal int Prune(Guid workspace, DateTimeOffset now)
    {
        using var db = Open(workspace);
        return db is null ? 0 : Remove(db, "DELETE FROM Encounters WHERE Joined < $cutoff", ("$cutoff", Cutoff(now)));
    }

    internal int Forget(Guid workspace, long? person)
    {
        using var db = Open(workspace);
        if (db is null) return 0;
        return person is { } id
            ? Remove(db, "DELETE FROM Encounters WHERE Person = (SELECT Person FROM Encounters WHERE Id = $id)", ("$id", id))
            : Remove(db, "DELETE FROM Encounters");
    }

    internal void DeleteWorkspace(Guid workspace)
    {
        // No pooled connections or WAL. Also remove SQLite sidecars left by an interrupted writer.
        if (!Directory.Exists(_root)) return;
        if (new DirectoryInfo(_root).Attributes.HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("The private history store must not be a link.");
        foreach (var suffix in new[] { "", "-journal", "-wal", "-shm" })
        {
            var path = FileFor(workspace) + suffix;
            File.Delete(path);
        }
    }

    DirectoryInfo EnsureDirectory() => OperatingSystem.IsWindows()
        ? Directory.CreateDirectory(_root) : Directory.CreateDirectory(_root, DirectoryMode);

    void CheckLocation(string path, bool readOnly)
    {
        var directory = readOnly ? new DirectoryInfo(_root) : EnsureDirectory();
        if (directory.Attributes.HasFlag(FileAttributes.ReparsePoint) ||
            new FileInfo(path).LinkTarget is not null) throw new IOException("The private history store must not be a link.");
        if (!readOnly && !OperatingSystem.IsWindows()) File.SetUnixFileMode(_root, DirectoryMode);
    }

    SqliteConnection? Open(Guid workspace, SqliteOpenMode mode = SqliteOpenMode.ReadWrite)
    {
        var path = FileFor(workspace);
        if (mode != SqliteOpenMode.ReadWriteCreate && !File.Exists(path)) return null;
        CheckLocation(path, mode == SqliteOpenMode.ReadOnly);
        var db = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path, Pooling = false, Mode = mode
        }.ToString());
        try
        {
            db.Open();
            if (mode != SqliteOpenMode.ReadOnly) Execute(db, "PRAGMA secure_delete = ON; PRAGMA journal_mode = DELETE;");
            if (mode == SqliteOpenMode.ReadWriteCreate) Execute(db, """
                CREATE TABLE IF NOT EXISTS Encounters (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT, Person TEXT NOT NULL, Name TEXT NOT NULL, Realm TEXT NOT NULL,
                    Class TEXT, Level INTEGER, Place TEXT, Joined INTEGER NOT NULL, LeftAt INTEGER, UNIQUE(Person, Joined));
                CREATE INDEX IF NOT EXISTS EncounterAge ON Encounters(Joined);
                """);
            return db;
        }
        catch
        {
            db.Dispose();
            throw;
        }
    }

    static string? OptionalText(SqliteDataReader row, int index) => row.IsDBNull(index) ? null : row.GetString(index);
    string FileFor(Guid workspace) => Path.Combine(_root, $"{workspace:D}{Extension}");

    static int Remove(SqliteConnection db, string sql, params (string Name, object? Value)[] values)
    {
        var count = Execute(db, sql, values);
        if (count > 0) Execute(db, "VACUUM");
        return count;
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
