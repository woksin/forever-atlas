namespace ForeverAtlas.Security.Pairing.Revoking;

[Command]
public sealed record RevokeDevice(PairedDeviceId DeviceId)
{
    public Revocation Handle(DevicePairing pairing, IHttpContextAccessor requests) =>
        new(PairingProtocol.CanManage(requests.HttpContext, write: true) && pairing.Revoke(DeviceId.Value));
}

public sealed record Revocation(bool Applied);
