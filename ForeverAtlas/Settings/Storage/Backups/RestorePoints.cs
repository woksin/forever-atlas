// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text.Json;

namespace ForeverAtlas.Settings.Storage.Backups;

public sealed record BackupPreferences(bool Enabled, int IntervalDays, int KeepLast, bool BeforeUpdate)
{
    internal static BackupPreferences Default { get; } = new(false, 7, 5, true);
    internal bool IsValid => IntervalDays is >= 1 and <= 365 && KeepLast is >= 1 and <= 30;
}

internal sealed record RestorePoint(Guid Workspace, Guid Id, DateTimeOffset Time, string Status, long? Bytes);
internal sealed record BackupOverview(BackupPreferences Preferences, RestorePoint[] Points, string? Failure);

internal sealed class RestorePoints(BackupDirectory directory)
{
    const string PreferencesFile = "preferences.json", VersionFile = "last-version.json", FailureFile = "failure.json";
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    internal BackupPreferences Preferences => ReadSetting<BackupPreferences>(PreferencesFile) switch
    {
        null => BackupPreferences.Default,
        { IsValid: true } preferences => preferences,
        _ => throw new InvalidDataException()
    };
    internal string? LastVersion => ReadSetting<string>(VersionFile);
    internal string? Failure => ReadSetting<string>(FailureFile);
    internal void RememberVersion(string version, CancellationToken token) => WriteSetting(VersionFile, version, token);
    internal void SetPreferences(BackupPreferences preferences, CancellationToken token)
    {
        foreach (var workspace in Entries().Select(entry => entry.Workspace).Distinct())
        {
            token.ThrowIfCancellationRequested();
            Rotate(workspace, preferences.KeepLast);
        }
        WriteSetting(PreferencesFile, preferences, token);
    }
    internal void RecordFailure(string code, CancellationToken token) => WriteSetting(FailureFile, code, token);
    internal void ClearFailure() => directory.Delete(FailureFile);

    internal RestorePoint[] List() => Entries().Select(entry =>
    {
        if (entry.Failed) return new RestorePoint(entry.Workspace, entry.Id, entry.Time, "failed", null);
        try
        {
            using var stream = directory.Read(entry.Name);
            return new(entry.Workspace, entry.Id, entry.Time, stream is null ? "unavailable" : "ready", stream?.Length);
        }
        catch (IOException) { return new(entry.Workspace, entry.Id, entry.Time, "unavailable", null); }
    }).ToArray();

    internal DateTimeOffset? LastAttempt(Guid workspace) => Entries(workspace).FirstOrDefault()?.Time;

    internal byte[]? Download(Guid workspace, Guid id, int maximumBytes) =>
        Entries(workspace).FirstOrDefault(entry => !entry.Failed && entry.Id == id) is { } found
            ? directory.ReadBytes(found.Name, maximumBytes) : null;

    internal void Record(Guid workspace, DateTimeOffset now, byte[]? bytes, int keep, CancellationToken token)
    {
        var suffix = bytes is null ? "failed" : "json";
        var name = $"{workspace:N}-{now.UtcTicks.ToString("D19", CultureInfo.InvariantCulture)}-{Guid.NewGuid():N}.{suffix}";
        directory.Write(name, bytes ?? [], token);
        Rotate(workspace, keep);
    }

    internal void Rotate(Guid workspace, int keep)
    {
        RemovePending(workspace);
        foreach (var group in Entries(workspace).GroupBy(entry => entry.Failed))
            foreach (var expired in group.Skip(group.Key ? 1 : keep)) directory.Delete(expired.Name);
    }

    internal void Erase(Guid workspace)
    {
        var prefix = $"{workspace:N}-";
        var owned = directory.Names().Where(name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToArray();
        foreach (var name in owned) directory.Delete(name);
        if (directory.Names().Any(name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))) throw new IOException();
    }

    void RemovePending(Guid workspace)
    {
        foreach (var name in directory.Names().Where(name => name.StartsWith($"{workspace:N}-", StringComparison.Ordinal) &&
                     name.EndsWith(".pending", StringComparison.Ordinal)).ToArray()) directory.Delete(name);
    }

    Entry[] Entries(Guid? workspace = null) => directory.Names().Select(Parse).OfType<Entry>()
        .Where(entry => workspace is null || entry.Workspace == workspace)
        .OrderByDescending(entry => entry.Time).ThenByDescending(entry => entry.Id).ToArray();

    static Entry? Parse(string name)
    {
        if (name.Length is not (90 or 92) || (name[85..] is not (".json" or ".failed")) || name[32] != '-' || name[52] != '-' ||
            !Guid.TryParseExact(name.AsSpan(0, 32), "N", out var workspace) ||
            !long.TryParse(name.AsSpan(33, 19), NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) ||
            ticks < 0 || ticks > DateTime.MaxValue.Ticks || !Guid.TryParseExact(name.AsSpan(53, 32), "N", out var id)) return null;
        return new(name, workspace, id, new(ticks, TimeSpan.Zero), name.Length == 92);
    }

    T? ReadSetting<T>(string name) where T : class => directory.ReadBytes(name, 4096) is { } bytes
        ? JsonSerializer.Deserialize<T>(bytes, _json) ?? throw new InvalidDataException() : null;

    void WriteSetting<T>(string name, T value, CancellationToken token) =>
        directory.Write(name, JsonSerializer.SerializeToUtf8Bytes(value, _json), token);

    sealed record Entry(string Name, Guid Workspace, Guid Id, DateTimeOffset Time, bool Failed);
}
