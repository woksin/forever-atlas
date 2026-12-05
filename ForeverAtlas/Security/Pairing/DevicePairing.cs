using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ForeverAtlas.Diagnostics.Logging;

namespace ForeverAtlas.Security.Pairing;

/// <summary>Instance-level LAN access. A single process owns the registry and serializes access changes.</summary>
public sealed class DevicePairing
{
    internal const int DeviceLimit = 32;
    const int AttemptLimit = 5;
    static readonly TimeSpan _codeLifetime = TimeSpan.FromMinutes(5);
    static readonly TimeSpan _lastSeenInterval = TimeSpan.FromHours(1);
    readonly Lock _gate = new();
    readonly Dictionary<Guid, CancellationTokenSource> _connections = [];
    readonly TimeProvider _clock;
    readonly ILogger<DevicePairing> _logger;
    readonly PairingFile? _file;
    long _lastSeenWrite;
    DateTimeOffset _persistedUtcWatermark;
    bool _restrictionWriteFailed;
    PairingState _state;
    PendingCode? _pending;

    internal DevicePairing(LanAccess? access, TimeProvider clock, ILogger<DevicePairing> logger)
    {
        Access = access;
        _clock = clock;
        _logger = logger;
        _lastSeenWrite = clock.GetTimestamp();
        _file = access is null ? null : new(access);
        _state = _file?.Load() ?? new(string.Empty, false, []);
        _persistedUtcWatermark = _state.UtcWatermark;
    }

    internal LanAccess? Access { get; }
    internal bool Enabled { get { lock (_gate) return _state.Enabled; } }

    internal (bool Enabled, IReadOnlyList<PairedDevice> Devices) Snapshot()
    {
        lock (_gate) return (_state.Enabled, _state.Devices);
    }

    internal bool SetEnabled(bool enabled)
    {
        lock (_gate)
        {
            if (_state.Enabled == enabled) return !_restrictionWriteFailed || PersistRestriction();
            if (enabled) return Save(_state with { Enabled = true });

            _state = _state with { Enabled = false };
            _pending = null;
            foreach (var connection in _connections.Values) Cancel(connection);
            _connections.Clear();
            return PersistRestriction();
        }
    }

    internal bool Revoke(Guid id)
    {
        lock (_gate)
        {
            var devices = _state.Devices.Where(device => device.Id != id).ToArray();
            if (devices.Length == _state.Devices.Count) return !_restrictionWriteFailed || PersistRestriction();

            _state = _state with { Devices = devices };
            if (_connections.Remove(id, out var connection)) Cancel(connection);
            return PersistRestriction();
        }
    }

    void Cancel(CancellationTokenSource connection)
    {
        try { connection.Cancel(); }
        catch (AggregateException)
        {
            ReviewedDiagnostic.Log(_logger, LogLevel.Warning, "A request abort callback failed after LAN access was restricted.");
        }
    }

    bool PersistRestriction()
    {
        if (Persist(_state)) return true;

        _restrictionWriteFailed = true;
        if (_file?.Discard() == true)
            ReviewedDiagnostic.Log(_logger, LogLevel.Error, "Could not save the LAN access restriction. Access is restricted in memory; the old registry was discarded.");
        else
            ReviewedDiagnostic.Log(_logger, LogLevel.Critical, "Could not save the LAN access restriction or discard the old registry. Access is restricted in memory only. Remove the stale registry or LAN configuration before restarting.");
        return false;
    }

    internal string? CreateCode()
    {
        lock (_gate)
        {
            if (!_state.Enabled || _state.Devices.Count >= DeviceLimit) return null;
            var code = RandomNumberGenerator.GetInt32(100_000_000).ToString("D8", CultureInfo.InvariantCulture);
            _pending = new(SHA256.HashData(Encoding.ASCII.GetBytes(code)), _clock.GetTimestamp(), AttemptLimit);
            return code;
        }
    }

    internal PairingOutcome Pair(string? code, string? name, out IssuedDeviceCredential? credential)
    {
        credential = null;
        lock (_gate)
        {
            if (!_state.Enabled || _pending is not { } pending || _clock.GetElapsedTime(pending.Created) >= _codeLifetime)
                return PairingOutcome.Refused;
            if (pending.Attempts == 0) return PairingOutcome.Locked;
            _pending = pending with { Attempts = pending.Attempts - 1 };
            if (!MatchesCode(pending, code) || !IsDeviceName(name)) return PairingOutcome.Refused;

            _pending = null;
            if (_state.Devices.Count >= DeviceLimit) return PairingOutcome.Refused;
            var token = RandomNumberGenerator.GetBytes(32);
            var now = ObserveUtcNow();
            var absoluteExpiry = PairedDevice.Deadline(now, Access!.DeviceCredentialLifetimeDays);
            var device = new PairedDevice(Guid.NewGuid(), name!.Trim(), now, now, Convert.ToHexString(SHA256.HashData(token)))
            {
                AbsoluteExpiresAt = absoluteExpiry
            };
            if (!Save(_state with { Devices = [.. _state.Devices, device] })) return PairingOutcome.StorageFailure;
            credential = new(Convert.ToHexString(token), absoluteExpiry);
            return PairingOutcome.Paired;
        }
    }

    internal PairedDeviceGrant? Authenticate(string? credential)
    {
        if (credential is not { Length: 64 } || !credential.All(Uri.IsHexDigit)) return null;
        var candidate = SHA256.HashData(Convert.FromHexString(credential));
        lock (_gate)
        {
            if (!_state.Enabled) return null;
            var now = ObserveUtcNow();
            if (!CheckpointExpiry(now)) return null;
            if (_state.Devices.FirstOrDefault(device =>
                    CryptographicOperations.FixedTimeEquals(Convert.FromHexString(device.CredentialHash), candidate)) is not { } match ||
                now >= CredentialExpiry(match)) return null;

            RecordLastSeen(match, now);
            if (!_connections.TryGetValue(match.Id, out var connection)) _connections[match.Id] = connection = new();
            // The accepted request itself counts as activity.
            return new(connection.Token, now, CredentialExpiry(match, now));
        }
    }

    internal void ObserveConnectionExpiry(DateTimeOffset deadline)
    {
        // The timer can reach its deadline even if the wall clock moved back meanwhile.
        lock (_gate) CheckpointExpiry(ObserveUtcNow(deadline));
    }

    internal DateTimeOffset CredentialExpiry(PairedDevice device) => CredentialExpiry(device, device.LastSeenAt);

    DateTimeOffset CredentialExpiry(PairedDevice device, DateTimeOffset lastSeenAt)
    {
        var idleExpiry = PairedDevice.Deadline(lastSeenAt, Access!.DeviceCredentialIdleDays);
        return idleExpiry < device.AbsoluteExpiresAt ? idleExpiry : device.AbsoluteExpiresAt;
    }

    DateTimeOffset ObserveUtcNow(DateTimeOffset minimum = default)
    {
        var now = _clock.GetUtcNow();
        if (now < minimum) now = minimum;
        if (now > _state.UtcWatermark) _state = _state with { UtcWatermark = now };
        return _state.UtcWatermark;
    }

    bool CheckpointExpiry(DateTimeOffset now)
    {
        // Never let the hourly checkpoint interval resurrect an observed expiry after restart.
        var crossedDeadline = _state.Devices.Any(device =>
        {
            var deadline = CredentialExpiry(device);
            return _persistedUtcWatermark < deadline && deadline <= now;
        });
        return !crossedDeadline || PersistRestriction();
    }

    void RecordLastSeen(PairedDevice match, DateTimeOffset now)
    {
        if (now > match.LastSeenAt)
            _state = _state with { Devices = _state.Devices.Select(device => device.Id == match.Id ? device with { LastSeenAt = now } : device).ToArray() };
        if (_clock.GetElapsedTime(_lastSeenWrite) < _lastSeenInterval) return;
        _lastSeenWrite = _clock.GetTimestamp();
        Persist(_state);
    }

    bool Save(PairingState state)
    {
        if (!Persist(state)) return false;
        _state = state;
        return true;
    }

    bool Persist(PairingState state)
    {
        if (_file?.Save(state) != true) return false;
        _persistedUtcWatermark = state.UtcWatermark;
        _restrictionWriteFailed = false;
        return true;
    }

    internal static bool IsDeviceName(string? name) => name is { Length: > 0 and <= 64 } &&
        !string.IsNullOrWhiteSpace(name) && !name.Any(char.IsControl);

    static bool MatchesCode(PendingCode pending, string? code) => code is { Length: 8 } && code.All(char.IsAsciiDigit) &&
        CryptographicOperations.FixedTimeEquals(pending.Hash, SHA256.HashData(Encoding.ASCII.GetBytes(code)));

    sealed record PendingCode(byte[] Hash, long Created, int Attempts);
}

internal readonly record struct PairedDeviceGrant(CancellationToken Revoked, DateTimeOffset AuthenticatedAt, DateTimeOffset ExpiresAt);

internal enum PairingOutcome { Refused, Locked, StorageFailure, Paired }

internal sealed class IssuedDeviceCredential(string value, DateTimeOffset absoluteExpiresAt)
{
    public string Value { get; } = value;
    public DateTimeOffset AbsoluteExpiresAt { get; } = absoluteExpiresAt;
}
