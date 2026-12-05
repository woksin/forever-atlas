using System.Security.Cryptography;
using System.Text.Json;

namespace ForeverAtlas.Specs.Security.Pairing;

public class when_authenticating_an_expired_device_credential : Specification
{
    [Theory]
    [InlineData(null, 29, 3, 3)] // Absolute expiry despite frequent use.
    [InlineData(null, 29, 1, 30)] // Idle expiry measured from the last use, not issuance.
    [InlineData(10, 9, 1, 1)] // The issued deadline survives a configuration change.
    public void should_refuse_at_the_earlier_deadline(int? lifetimeDays, int usageIntervalDays, int uses, int daysAfterLastUse)
    {
        using var fixture = new PairingFixture();
        var pairing = fixture.Start(lifetimeDays is { } days ? fixture.Access with { DeviceCredentialLifetimeDays = days } : null);
        pairing.SetEnabled(true).ShouldBeTrue();
        var credential = PairingFixture.PairDevice(pairing);
        for (var use = 0; use < uses; use++)
        {
            fixture.Clock.Advance(TimeSpan.FromDays(usageIntervalDays));
            pairing.Authenticate(credential.Value).ShouldNotBeNull();
        }
        var restarted = fixture.Start();
        fixture.Clock.Advance(TimeSpan.FromDays(daysAfterLastUse));

        restarted.Authenticate(credential.Value).ShouldBeNull();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_not_restore_expired_access_after_clock_rollback(bool restart)
    {
        using var fixture = new PairingFixture();
        var access = fixture.Access with { DeviceCredentialLifetimeDays = 1 };
        var pairing = fixture.Start(access);
        pairing.SetEnabled(true).ShouldBeTrue();
        var credential = PairingFixture.PairDevice(pairing);
        var beforeExpiry = credential.AbsoluteExpiresAt.AddMinutes(-1);
        fixture.Clock.SetUtcNow(beforeExpiry);
        pairing.Authenticate(credential.Value).ShouldNotBeNull();
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        pairing.Authenticate(credential.Value).ShouldBeNull();

        fixture.Clock.AdjustTime(beforeExpiry);
        var afterRollback = restart ? fixture.Start(access) : pairing;

        afterRollback.Authenticate(credential.Value).ShouldBeNull();
    }

    [Fact]
    public void should_measure_legacy_credential_lifetime_from_original_issuance()
    {
        using var fixture = new PairingFixture();
        var credential = RandomNumberGenerator.GetBytes(32);
        var now = fixture.Clock.GetUtcNow();
        var oldRegistry = new
        {
            fixture.Access.Authority,
            Enabled = true,
            Devices = new[]
            {
                new
                {
                    Id = Guid.NewGuid(),
                    Name = "Test device",
                    CreatedAt = now.AddDays(-90).AddSeconds(1),
                    LastSeenAt = now.AddDays(-1),
                    CredentialHash = Convert.ToHexString(SHA256.HashData(credential))
                }
            }
        };
        File.WriteAllText(Path.Combine(fixture.Access.StateDirectory, "devices.json"), JsonSerializer.Serialize(oldRegistry));
        var pairing = fixture.Start();
        var token = Convert.ToHexString(credential);
        pairing.Authenticate(token).ShouldNotBeNull();
        fixture.Clock.Advance(TimeSpan.FromSeconds(1));

        pairing.Authenticate(token).ShouldBeNull();
    }
}
