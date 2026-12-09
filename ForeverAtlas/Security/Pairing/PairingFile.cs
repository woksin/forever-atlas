using System.Text.Json;

namespace ForeverAtlas.Security.Pairing;

internal sealed record PairedDevice(Guid Id, string Name, DateTimeOffset CreatedAt, DateTimeOffset LastSeenAt, string CredentialHash)
{
    public DateTimeOffset AbsoluteExpiresAt { get; init; }

    public static DateTimeOffset Deadline(DateTimeOffset from, int days)
    {
        var utc = from.ToUniversalTime();
        return days >= (DateTimeOffset.MaxValue - utc).TotalDays ? DateTimeOffset.MaxValue : utc.AddDays(days);
    }
}
internal sealed record PairingState(string Authority, bool Enabled, IReadOnlyList<PairedDevice> Devices)
{
    public DateTimeOffset UtcWatermark { get; init; }
}

/// <summary>Atomic instance-local state, deliberately not a Chronicle or workspace store.</summary>
internal sealed class PairingFile(LanAccess access)
{
    const string FileName = "devices.json";
    const UnixFileMode PrivateFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    readonly string _path = Path.Combine(access.StateDirectory, FileName);

    public PairingState Load()
    {
        try
        {
            using var file = File.OpenRead(_path);
            if (file.Length > 32_768 || JsonSerializer.Deserialize<PairingState>(file) is not { } stored || !IsValid(stored))
                throw new JsonException();
            if (stored.Authority == access.Authority) return UpgradeLegacyRegistry(stored);
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new InvalidOperationException("Could not read the instance device registry.");
        }
        return new(access.Authority, false, []);
    }

    public bool Save(PairingState state)
    {
        var temp = Path.Combine(access.StateDirectory, $"{Guid.NewGuid():N}.tmp");
        try
        {
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
            if (OperatingSystem.IsWindows()) Directory.CreateDirectory(access.StateDirectory);
            else
            {
                Directory.CreateDirectory(access.StateDirectory, PrivateFile | UnixFileMode.UserExecute);
                options.UnixCreateMode = PrivateFile;
            }
            using (var stream = new FileStream(temp, options))
            {
                JsonSerializer.Serialize(stream, state);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temp, _path, overwrite: true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(temp); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
            return false;
        }
    }

    // If a restrictive update cannot replace the file, prefer an empty registry on restart over stale access.
    public bool Discard()
    {
        try { File.Delete(_path); }
        catch (DirectoryNotFoundException) { }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
        return true;
    }

    // Legacy registries use original issuance times and the last activity already on disk.
    static PairingState UpgradeLegacyRegistry(PairingState stored) => stored with
    {
        Devices = stored.Devices.Select(device => device.AbsoluteExpiresAt == default
            ? device with { AbsoluteExpiresAt = PairedDevice.Deadline(device.CreatedAt, LanAccess.DefaultDeviceCredentialLifetimeDays) }
            : device).ToArray(),
        UtcWatermark = stored.Devices.Select(device => device.LastSeenAt).Append(stored.UtcWatermark).Max().ToUniversalTime()
    };

    static bool IsValid(PairingState state) => !string.IsNullOrEmpty(state.Authority) &&
        state.Devices is { Count: <= DevicePairing.DeviceLimit } && state.Devices.All(IsValidDevice) &&
        state.Devices.Select(device => device.Id).Distinct().Count() == state.Devices.Count;

    static bool IsValidDevice(PairedDevice device) => device is not null && device.Id != Guid.Empty && DevicePairing.IsDeviceName(device.Name) &&
        HasValidCredentialDates(device) && device.CredentialHash is { Length: 64 } && device.CredentialHash.All(Uri.IsHexDigit);

    static bool HasValidCredentialDates(PairedDevice device) => device.CreatedAt != default && device.LastSeenAt >= device.CreatedAt &&
        (device.AbsoluteExpiresAt == default || device.AbsoluteExpiresAt > device.CreatedAt);
}
