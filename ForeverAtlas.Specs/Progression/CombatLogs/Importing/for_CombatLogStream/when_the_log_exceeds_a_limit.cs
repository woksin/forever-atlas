using System.Text;

namespace ForeverAtlas.Specs.Progression.CombatLogs.Importing.for_CombatLogStream;

public class when_the_log_exceeds_a_limit : Specification
{
    [Theory]
    [InlineData("row size")]
    [InlineData("row count")]
    [InlineData("observation count")]
    public async Task should_refuse_the_entire_capture(string limit)
    {
        var fixture = CombatLogFixture.Text;
        const string death = "2/7 19:00:11.000  UNIT_DIED,0000000000000000,nil,0x80000000,0x80000000,Player-99-00000001,\"Samplehero-ExampleRealm\",0x511,0x0,0\n";
        var suffix = limit switch
        {
            "row size" => new string('x', (16 * 1024) + 1) + "\n",
            "row count" => new string('\n', 1_000_001),
            _ => string.Concat(Enumerable.Repeat(death, 257))
        };
        var read = await CombatLogFixture.ReadResult(Encoding.UTF8.GetBytes(fixture + suffix));
        (read.Capture is null, string.IsNullOrEmpty(read.Refusal)).ShouldEqual((true, false));
    }
}
