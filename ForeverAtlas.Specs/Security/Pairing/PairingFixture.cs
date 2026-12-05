using ForeverAtlas.Security.Pairing;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Security.Pairing;

internal sealed class PairingFixture : IDisposable
{
    readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory();

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
    public LanAccess Access => new("atlas.home.arpa", 8443, "https", _directory.FullName);

    public DevicePairing Start(LanAccess? access = null) => new(access ?? Access, Clock, NullLogger<DevicePairing>.Instance);

    public static IssuedDeviceCredential PairDevice(DevicePairing pairing)
    {
        pairing.Pair(pairing.CreateCode(), "Test device", out var credential).ShouldEqual(PairingOutcome.Paired);
        return credential!;
    }

    public void Dispose() => _directory.Delete(recursive: true);
}
