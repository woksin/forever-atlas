namespace ForeverAtlas.Security.Pairing.Listing;

[ReadModel]
public sealed record PairingStatus(string? LanUrl, bool Enabled, bool CanCreateCode, IReadOnlyList<PairedDeviceSummary> Devices)
{
    public bool AllowInsecureLan { get; init; }

    public static PairingStatus? LocalPairingStatus(DevicePairing pairing, IHttpContextAccessor requests)
    {
        if (!PairingProtocol.CanManage(requests.HttpContext, write: false)) return null;
        var (enabled, devices) = pairing.Snapshot();
        return new(pairing.Access?.Authority, enabled, enabled && devices.Count < DevicePairing.DeviceLimit,
            devices.OrderByDescending(device => device.CreatedAt).Select(device => new PairedDeviceSummary(
                new PairedDeviceId(device.Id), device.Name, device.CreatedAt, device.LastSeenAt)
            {
                ExpiresAt = pairing.CredentialExpiry(device)
            }).ToArray())
        {
            AllowInsecureLan = pairing.Access?.AllowInsecureLan == true
        };
    }
}

public sealed record PairedDeviceSummary(PairedDeviceId Id, string Name, DateTimeOffset CreatedAt, DateTimeOffset LastSeenAt)
{
    public DateTimeOffset ExpiresAt { get; init; }
}
