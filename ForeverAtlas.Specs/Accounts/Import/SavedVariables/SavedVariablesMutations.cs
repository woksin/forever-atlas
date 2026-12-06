using TestContext = Xunit.TestContext;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables;

static class SavedVariablesMutations
{
    internal static string Fixture() => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "savedvariables", "ForeverAtlas.v1.lua"));

    internal static IEnumerable<string> Seeded(string fixture, int seed)
    {
        var random = new Random(seed);
        string[] literals = ["-9223372036854775808", "9223372036854775807", "9223372036854775808", "0xFFFFFFFFFFFFFFFF", "1e309", "-0.0", ".5", "1e-324", "0x", "\\"];
        string[] escapes = ["\\q", "\\x", "\\xZ0", "\\256", "\\255", "\\z   ", "\\n"];
        for (var index = 0; index < 6; index++)
        {
            yield return fixture[..random.Next(fixture.Length)];
            var depth = random.Next(28, 42);
            yield return Metadata(fixture, new string('{', depth) + "0" + new string('}', depth));
            yield return Metadata(fixture, $"\"{new string('x', random.Next(65_530, 65_570))}\"");
            yield return Metadata(fixture, $"\"{escapes[random.Next(escapes.Length)]}\"");
            yield return fixture.Replace("exportedAt = 1764849600,", $"exportedAt = {literals[random.Next(literals.Length)]},", StringComparison.Ordinal);
            yield return fixture.Replace("level = 35,", $"level = 35, level = {random.Next(1, 60)},", StringComparison.Ordinal);
        }
    }

    internal static string Metadata(string fixture, string literal) =>
        fixture.Replace("futureMetadata = false,", $"futureMetadata = {literal},", StringComparison.Ordinal);

    internal static Task<T> WithinBudget<T>(Func<T> run) => Task.Run(run).WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);
}
