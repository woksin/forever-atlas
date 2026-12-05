using System.Text;
using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.CombatLogs;
using ForeverAtlas.Progression.CombatLogs.Importing;

namespace ForeverAtlas.Specs.Progression.CombatLogs.Importing.for_CombatLogStream;

public class when_reading_the_combat_log_fixture : Specification
{
    CombatLogCapture _capture = null!;

    async Task Because() => _capture = await CombatLogFixture.Read(Encoding.UTF8.GetBytes(CombatLogFixture.Text));

    [Fact]
    public void should_record_one_raid_with_only_the_roster_character() =>
        (_capture.Raids.Single().Instance, _capture.Raids.Single().CharacterIds.Single())
            .ShouldEqual(("Synthetic Vault", CombatLogFixture.Hero));

    [Fact]
    public void should_count_one_use_per_matching_rule() =>
        _capture.Raids.Single().Uses.Select(use => (use.CharacterId, use.ItemId)).ToArray()
            .ShouldEqual(new[] { (CombatLogFixture.Hero, 99010), (CombatLogFixture.Hero, 99011) });

    [Fact]
    public void should_count_two_attempts_with_their_observed_outcomes() =>
        _capture.Raids.Single().Attempts.Select(attempt => (attempt.Boss, attempt.Success)).ToArray()
            .ShouldEqual(new[] { ("Fictional, the Test Boss", (bool?)false), ("Fictional, the Test Boss", (bool?)true) });

    [Fact]
    public void should_record_only_the_own_character_death() =>
        _capture.Deaths.Single().ShouldEqual(new CombatLogDeath(CombatLogFixture.Hero,
            new(2026, 2, 7, 19, 0, 5, TimeSpan.Zero), "Synthetic Vault"));

    [Fact]
    public void should_not_mark_the_fixture_partial() => _capture.Partial.ShouldBeFalse();

    [Theory]
    [InlineData("Unrelated-OtherRealm")]
    [InlineData("Player-99-00000002")]
    public void should_not_retain_unrelated_player_evidence(string identity) =>
        JsonSerializer.Serialize(_capture).Contains(identity, StringComparison.Ordinal).ShouldBeFalse();
}

public class when_the_log_has_no_roster_player_guids : Specification
{
    [Theory]
    [InlineData("Pet-0-0-0-0-99-00000001")]
    [InlineData("Creature-0-0-0-0-99-00000001")]
    public async Task should_not_recognise_a_non_player_with_an_own_character_name(string guid)
    {
        var log = CombatLogFixture.Text.Replace("Player-99-00000001", guid, StringComparison.Ordinal);
        var capture = await CombatLogFixture.Read(Encoding.UTF8.GetBytes(log));
        (capture.Raids.Length, capture.Deaths.Length, capture.IsValid()).ShouldEqual((0, 0, false));
    }
}

public class when_the_log_has_a_streaming_gap : Specification
{
    [Theory]
    [InlineData("overlong line", 1)]
    [InlineData("line cap", 2)]
    [InlineData("invalid UTF-8", 1)]
    [InlineData("truncated final line", 1)]
    public async Task should_keep_the_readable_prefix_and_mark_it_partial(string gap, int expectedDeaths)
    {
        var capture = await CombatLogFixture.Read(WithGap(gap));
        (capture.Partial, capture.Raids.Length, capture.Deaths.Length).ShouldEqual((true, 1, expectedDeaths));
    }

    static byte[] WithGap(string gap)
    {
        const string death = "2/7 19:00:11.000  UNIT_DIED,0000000000000000,nil,0x80000000,0x80000000,Player-99-00000001,\"Samplehero-ExampleRealm\",0x511,0x0,0";
        var fixture = CombatLogFixture.Text;
        return gap switch
        {
            "overlong line" => Encoding.UTF8.GetBytes(fixture + death + "," + new string('x', 16 * 1024) + "\n"),
            "line cap" => Encoding.UTF8.GetBytes(fixture + new string('\n', 999_999 - fixture.Count(character => character == '\n')) + death + "\n" + death + "\n"),
            "invalid UTF-8" => [.. Encoding.UTF8.GetBytes(fixture + death + ","), 0xff, (byte)'\n'],
            "truncated final line" => Encoding.UTF8.GetBytes(fixture.TrimEnd('\r', '\n')),
            _ => throw new ArgumentOutOfRangeException(nameof(gap)),
        };
    }
}

static class CombatLogFixture
{
    internal static readonly CharacterId Hero = new(new Guid("8eb3ba7b-30ff-4ea0-9865-8b36ae61ce6c"));
    internal static string Text => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "combat-log", "WoWCombatLog.txt"));

    internal static async Task<CombatLogCapture> Read(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        var roster = new Dictionary<string, CharacterId>(StringComparer.OrdinalIgnoreCase) { ["Samplehero-ExampleRealm"] = Hero };
        var rules = new Dictionary<int, ConsumableRule> { [99003] = new(99010, UseTrigger.Cast), [99004] = new(99011, UseTrigger.Aura) };
        return (await CombatLogStream.Read(stream, new(2026, TimeSpan.Zero, roster, rules), TestContext.Current.CancellationToken))!;
    }
}
