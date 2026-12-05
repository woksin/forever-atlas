namespace ForeverAtlas.Security.Pairing.Access;

[Command]
public sealed record SetLanAccess(bool Enabled)
{
    public LanAccessChange Handle(DevicePairing pairing, IHttpContextAccessor requests) =>
        new(PairingProtocol.CanManage(requests.HttpContext, write: true) && pairing.SetEnabled(Enabled));
}

public sealed record LanAccessChange(bool Applied);
