using System.Diagnostics.CodeAnalysis;
using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Market.Analytics;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Settings.Storage.Overview;

/// <summary>A point-in-time summary of the local Atlas SQLite deployment, not of the selected workspace.</summary>
[ReadModel]
public record StorageOverview(
    IEnumerable<SqliteStoreSize> Stores,
    bool EventCountsAvailable,
    IEnumerable<StoredEventCount> EventCounts)
{
    const int MaxEventGroups = 1000;

    /// <summary>Reads file lengths and groups event-log metadata without loading event contents.</summary>
    public static async Task<StorageOverview?> LocalStorageOverview(
        IConfiguration configuration, IHttpContextAccessor requests, MarketAnalyticsStore analytics, CancellationToken cancellationToken)
    {
        if (!CanRead(requests.HttpContext)) return null;

        var stores = MeasureStoreFiles(configuration, analytics, out var eventLogPath);
        var counts = eventLogPath is null ? null : await ReadEventCounts(eventLogPath, cancellationToken);
        return new(stores, counts is not null, counts ?? []);
    }

    internal static IReadOnlyList<SqliteStoreSize> MeasureStoreFiles(
        IConfiguration configuration, MarketAnalyticsStore analytics, out string? eventLogPath)
    {
        var stores = new List<SqliteStoreSize>();
        eventLogPath = MeasureChronicle(configuration, stores);
        if (ReadModelPath(configuration.GetConnectionString("Cratis")) is { } readModelPath)
        {
            stores.Add(Measure(readModelPath, isReadModel: true));
        }

        if (analytics.FilePath is { } analyticsPath)
        {
            stores.Add(Measure(analyticsPath, isReadModel: false) with { IsAnalytical = true });
        }

        return stores;
    }

    // The trusted local deployment binds to loopback on the host; Compose can reach Kestrel via a bridge.
    static bool CanRead(HttpContext? http) => http?.Request is { } request &&
        ProviderDestination.IsLoopbackHost(request.Host.Host.ToLowerInvariant()) &&
        LocalRequest.IsSameOrigin(request, requireOrigin: false);

    static string? MeasureChronicle(IConfiguration configuration, List<SqliteStoreSize> stores)
    {
        // Chronicle's files are inside its container; any on this machine are stale and must not be reported.
        if (string.Equals(configuration["Storage:ChronicleFilesLocal"], "false", StringComparison.OrdinalIgnoreCase)) return null;

        var clusterPath = configuration["Storage:ChronicleDatabasePath"];
        if (!IsLocalDatabasePath(clusterPath)) return null;

        stores.Add(Measure(clusterPath, isReadModel: false));
        var eventStore = configuration["Cratis:Chronicle:EventStore"];
        if (!IsIdentifier(eventStore)) return null;

        // Chronicle SQLite layout in the supported Compose and Aspire deployments (see ADR 0188).
        var prefix = Path.Combine(Path.GetDirectoryName(clusterPath)!, $"{Path.GetFileNameWithoutExtension(clusterPath)}+es+{eventStore}");
        var extension = Path.GetExtension(clusterPath);
        var eventLogPath = $"{prefix}+Default{extension}";
        stores.Add(Measure(prefix + extension, isReadModel: false));
        stores.Add(Measure(eventLogPath, isReadModel: false));
        return eventLogPath;
    }

    static bool IsIdentifier([NotNullWhen(true)] string? value) =>
        value is { Length: > 0 and <= 128 } && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');

    static bool IsLocalDatabasePath([NotNullWhen(true)] string? path) =>
        !string.IsNullOrEmpty(path) && Path.IsPathFullyQualified(path) && Path.HasExtension(path);

    static string? ReadModelPath(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString)) return null;
        try
        {
            var sqlite = new SqliteConnectionStringBuilder(connectionString);
            return sqlite.Mode != SqliteOpenMode.Memory && IsLocalDatabasePath(sqlite.DataSource) ? sqlite.DataSource : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    static SqliteStoreSize Measure(string path, bool isReadModel)
    {
        long? bytes;
        try
        {
            bytes = new FileInfo(path).Length;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            bytes = null;
        }

        return new(Path.GetFileName(path), bytes, isReadModel);
    }

    static async Task<StoredEventCount[]?> ReadEventCounts(string path, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = path,
                Mode = SqliteOpenMode.ReadOnly,
                Pooling = false,
                DefaultTimeout = 2,
            }.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var query = connection.CreateCommand();
            query.CommandText = """
                SELECT [Type] AS category, COALESCE(NULLIF([EventSource], ''), NULLIF(NULLIF([EventSourceType], ''), 'Default')) AS source, COUNT(*)
                FROM [event-log]
                GROUP BY category, source
                LIMIT $limit
                """;
            query.Parameters.AddWithValue("$limit", MaxEventGroups + 1);

            await using var rows = await query.ExecuteReaderAsync(cancellationToken);
            var counts = new List<StoredEventCount>();
            while (await rows.ReadAsync(cancellationToken))
            {
                if (counts.Count == MaxEventGroups) return null; // Do not present truncated counts as complete.
                var category = rows.GetString(0);
                var source = rows.IsDBNull(1) ? null : rows.GetString(1);
                counts.Add(new(IsIdentifier(category) ? category : null, IsIdentifier(source) ? source : null, rows.GetInt64(2)));
            }

            return counts.GroupBy(row => (row.Category, row.Source))
                .Select(group => new StoredEventCount(group.Key.Category, group.Key.Source, group.Sum(row => row.Count)))
                .OrderBy(row => row.Category, StringComparer.Ordinal)
                .ThenBy(row => row.Source, StringComparer.Ordinal)
                .ToArray();
        }
        catch (SqliteException)
        {
            // Missing, locked or incompatible database. Do not return zero or expose SQLite errors/paths.
            return null;
        }
    }
}

/// <summary>Logical file length (not allocated disk blocks), with no directory name.</summary>
public record SqliteStoreSize(string Name, long? Bytes, bool IsReadModel, bool IsAnalytical = false);

/// <summary>A count by recorded Chronicle type and source metadata; never a source instance ID.</summary>
public record StoredEventCount(string? Category, string? Source, long Count);
