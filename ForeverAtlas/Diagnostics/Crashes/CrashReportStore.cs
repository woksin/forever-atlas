using System.Text.Json;

namespace ForeverAtlas.Diagnostics.Crashes;

/// <summary>App-local crash preferences and redacted reports, independent of the workspace event store.</summary>
public sealed class CrashReportStore(TimeProvider clock)
{
    internal const int MaxReports = 50;
    const int MaxBytes = 256 * 1024;
    static readonly TimeSpan _retention = TimeSpan.FromDays(30);
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { RespectRequiredConstructorParameters = true };
    readonly object _gate = new();

    internal bool Enabled
    {
        get { lock (_gate) return Load().Enabled; }
    }

    internal void SetEnabled(bool enabled)
    {
        lock (_gate)
        {
            var state = Load();
            if (state.Enabled != enabled) Save(state with { Enabled = enabled });
        }
    }

    internal void Capture(Func<DateTimeOffset, CrashReportPayload?> redact)
    {
        lock (_gate)
        {
            var state = Load();
            if (!state.Enabled) return;
            if (redact(clock.GetUtcNow()) is not { } payload) return;
            state.Reports.Insert(0, new(Guid.NewGuid(), payload));
            Save(state);
        }
    }

    internal (bool Enabled, StoredCrashReport[] Reports) Read()
    {
        lock (_gate)
        {
            var state = Load();
            return (state.Enabled, state.Reports.ToArray());
        }
    }

    internal void Delete(Guid? id = null)
    {
        lock (_gate)
        {
            if (id is null)
            {
                // Clear all must work on an oversized or corrupt store, so delete the fixed-path files without parsing.
                var path = StorePath();
                File.Delete(path + ".pending");
                File.Delete(path);
                return;
            }

            var state = Load();
            if (state.Reports.RemoveAll(report => id is null || report.Id == id) > 0) Save(state);
        }
    }

    static string StorePath()
    {
        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        if (!Path.IsPathFullyQualified(localData)) throw new IOException("Local application data is unavailable.");
        return Path.Combine(localData, "ForeverAtlas", "crash-reports", "state.json");
    }

    State Load()
    {
        var path = StorePath();
        // Recover a leftover temporary file after an interrupted replacement; it was never committed.
        if (File.Exists(path + ".pending")) File.Delete(path + ".pending");
        var state = ReadFile(path);
        var cutoff = clock.GetUtcNow() - _retention;
        if (state.Reports.RemoveAll(report => report.Payload.CapturedAt <= cutoff) > 0) Save(state);
        return state;
    }

    static State ReadFile(string path)
    {
        try
        {
            using var file = File.OpenRead(path);
            if (file.Length > MaxBytes) throw new IOException("The crash report store exceeds its size limit.");
            var state = JsonSerializer.Deserialize<State>(file, _json) ?? throw new JsonException();
            if (state.Reports is null || state.Reports.Count > MaxReports || state.Reports.Any(report => report?.Payload is null))
                throw new JsonException();
            return state;
        }
        catch (FileNotFoundException) { return new(false, []); }
        catch (DirectoryNotFoundException) { return new(false, []); }
    }

    static void Save(State state)
    {
        if (state.Reports.Count > MaxReports) state.Reports.RemoveRange(MaxReports, state.Reports.Count - MaxReports);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(state, _json);
        while (bytes.Length > MaxBytes)
        {
            state.Reports.RemoveAt(state.Reports.Count - 1);
            bytes = JsonSerializer.SerializeToUtf8Bytes(state, _json);
        }

        var path = StorePath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var pending = path + ".pending";
        var options = new FileStreamOptions { Access = FileAccess.Write, Mode = FileMode.CreateNew };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        try
        {
            using (var file = new FileStream(pending, options))
            {
                file.Write(bytes);
                file.Flush(flushToDisk: true);
            }
            File.Move(pending, path, overwrite: true);
        }
        finally
        {
            File.Delete(pending);
        }
    }

    sealed record State(bool Enabled, List<StoredCrashReport> Reports);
}
