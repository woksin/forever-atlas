using ForeverAtlas.Security.Pairing;

namespace ForeverAtlas.Specs.Security.Pairing;

public class when_using_a_pairing_code : Specification
{
    [Fact]
    public void should_refuse_reuse_after_a_successful_pairing()
    {
        using var fixture = new PairingFixture();
        var pairing = fixture.Start();
        pairing.SetEnabled(true).ShouldBeTrue();
        var code = pairing.CreateCode();
        pairing.Pair(code, "First device", out _).ShouldEqual(PairingOutcome.Paired);

        pairing.Pair(code, "Second device", out _).ShouldEqual(PairingOutcome.Refused);
    }

    [Fact]
    public void should_refuse_the_correct_code_after_five_minutes()
    {
        using var fixture = new PairingFixture();
        var pairing = fixture.Start();
        pairing.SetEnabled(true).ShouldBeTrue();
        var code = pairing.CreateCode();
        code.ShouldNotBeNull();
        fixture.Clock.Advance(TimeSpan.FromMinutes(5));

        pairing.Pair(code, "Test device", out _).ShouldEqual(PairingOutcome.Refused);
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    public void should_lock_the_code_after_five_failures(int failures, bool locked)
    {
        using var fixture = new PairingFixture();
        var pairing = fixture.Start();
        pairing.SetEnabled(true).ShouldBeTrue();
        var code = pairing.CreateCode();
        var incorrectCode = code == "00000000" ? "00000001" : "00000000";
        for (var attempt = 0; attempt < failures; attempt++)
            pairing.Pair(incorrectCode, "Test device", out _).ShouldEqual(PairingOutcome.Refused);

        pairing.Pair(code, "Test device", out _).ShouldEqual(locked ? PairingOutcome.Locked : PairingOutcome.Paired);
    }
}
