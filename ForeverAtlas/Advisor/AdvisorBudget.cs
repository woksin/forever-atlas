using System.Globalization;
using ForeverAtlas.Workspaces;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Advisor;

internal sealed class AdvisorBudget(TimeProvider clock)
{
    const int DailyLimit = 60;
    const int McpDailyLimit = 1_000;
    readonly string _path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
        Environment.SpecialFolderOption.DoNotVerify), "ForeverAtlas", "Advisor", "budget.sqlite");

    internal AdvisorBudget(TimeProvider clock, string path) : this(clock) => _path = path;

    public int RemainingToday(WorkspaceId workspace)
    {
        using var connection = Open();
        using var read = ForToday(connection, workspace, "SELECT Calls FROM AdvisorBudget WHERE Workspace = $workspace AND UtcDay = $day");
        return DailyLimit - (int)(read.ExecuteScalar() as long? ?? 0);
    }

    public bool TryAcquire(WorkspaceId workspace)
    {
        using var connection = Open();
        using var reserve = ForToday(connection, workspace, """
            INSERT INTO AdvisorBudget (Workspace, UtcDay, Calls) VALUES ($workspace, $day, 1)
            ON CONFLICT (Workspace, UtcDay) DO UPDATE SET Calls = Calls + 1 WHERE Calls < $limit
            """);
        reserve.Parameters.AddWithValue("$limit", DailyLimit);
        return reserve.ExecuteNonQuery() == 1;
    }

    public bool TryAcquireMcp(WorkspaceId workspace)
    {
        using var connection = Open();
        using var reserve = ForToday(connection, workspace, """
            INSERT INTO McpBudget (Workspace, UtcDay, Calls) VALUES ($workspace, $day, 1)
            ON CONFLICT (Workspace, UtcDay) DO UPDATE SET Calls = Calls + 1 WHERE Calls < $limit
            """);
        reserve.Parameters.AddWithValue("$limit", McpDailyLimit);
        return reserve.ExecuteNonQuery() == 1;
    }

    SqliteConnection Open()
    {
        if (!Path.IsPathFullyQualified(_path)) throw new IOException();
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = _path, DefaultTimeout = 3, Pooling = false }.ToString());
        try
        {
            connection.Open();
            using var schema = connection.CreateCommand();
            schema.CommandText = """
                CREATE TABLE IF NOT EXISTS AdvisorBudget (
                    Workspace TEXT NOT NULL, UtcDay TEXT NOT NULL, Calls INTEGER NOT NULL CHECK (Calls BETWEEN 1 AND 60),
                    PRIMARY KEY (Workspace, UtcDay)
                );
                CREATE TABLE IF NOT EXISTS McpBudget (
                    Workspace TEXT NOT NULL, UtcDay TEXT NOT NULL, Calls INTEGER NOT NULL CHECK (Calls > 0),
                    PRIMARY KEY (Workspace, UtcDay)
                );
                """;
            schema.ExecuteNonQuery();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    SqliteCommand ForToday(SqliteConnection connection, WorkspaceId workspace, string statement)
    {
        var command = connection.CreateCommand();
        command.CommandText = statement;
        command.Parameters.AddWithValue("$workspace", workspace.Value.ToString("D"));
        command.Parameters.AddWithValue("$day", clock.GetUtcNow().UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        return command;
    }
}
