extern alias connector;

using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;
using AddonCharacter = connector::ForeverAtlas.Connector.AddonCharacter;
using ConnectorSettings = connector::ForeverAtlas.Connector.ConnectorSettings;

namespace ForeverAtlas.Specs.Connector.for_AddonCharacter;

public class when_reading_the_players_characters : Specification
{
    const string Brannoc = """["Mirefall:Brannoc"] = { name = "Brannoc" },""";
    static readonly Guid _workspace = Guid.Parse("7f1c2a52-6a0e-4c5e-9a55-0d9f0d6a1b11");

    [Theory]
    [InlineData("Mirefall:Brannoc")]
    [InlineData("Tåkeheim:Ærlig")]
    public void should_derive_the_id_the_app_gives_the_same_character(string key)
    {
        var character = AddonCharacter.Read(_workspace, File("token-one", $$"""["{{key}}"] = { name = "Brannoc" },""")).Single();

        character.Id.ShouldEqual(CharacterId.For(_workspace, "token-one", ForeverAtlasSavedVariablesNormalizer.SourceKeyFor(key)).Value);
        (character.Name, character.Key).ShouldEqual(("Brannoc", key));
    }

    [Fact]
    public void should_keep_two_characters_with_one_name_apart()
    {
        var characters = AddonCharacter.Read(_workspace, File("token-one", Brannoc + """["Duskmoor:Brannoc"] = { name = "Brannoc" },"""));

        characters.Select(character => character.Key).ShouldEqual(["Mirefall:Brannoc", "Duskmoor:Brannoc"]);
        characters.Select(character => character.Id).Distinct().Count().ShouldEqual(2);
    }

    [Theory]
    [InlineData("""[7] = { name = "Orla" },""")]
    [InlineData("""[" "] = { name = "Orla" },""")]
    [InlineData("""["Mirefall:Orla"] = "Orla",""")]
    [InlineData("""["Mirefall:Orla"] = {},""")]
    [InlineData("""["Mirefall:Orla"] = { name = 7 },""")]
    [InlineData("""["Mirefall:Orla"] = { name = "Or\nla" },""")]
    public void should_skip_a_malformed_entry(string malformed) =>
        AddonCharacter.Read(_workspace, File("token-one", malformed + Brannoc)).Single().Name.ShouldEqual("Brannoc");

    [Theory]
    [InlineData("ForeverAtlasDB = {")]
    [InlineData("OtherDB = {}")]
    [InlineData("""ForeverAtlasDB = { characters = { ["Mirefall:Brannoc"] = { name = "Brannoc" } } }""")]
    [InlineData("""ForeverAtlasDB = { accountToken = "token-one" }""")]
    public void should_refuse_a_file_without_a_character_list(string content) =>
        Assert.Throws<InvalidDataException>(() => AddonCharacter.Read(_workspace, content)).ToString().ShouldNotContain("Mirefall");

    [Fact]
    public async Task should_merge_the_same_character_from_several_configured_files()
    {
        var temp = OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath();
        var root = Directory.CreateDirectory(Path.Combine(temp, $"forever-atlas-spec-{Guid.NewGuid():N}"));
        try
        {
            var settings = new ConnectorSettings
            {
                WorkspaceId = _workspace,
                WowRoots = [root.FullName],
                Sources =
                [
                    new(0, Write(root, "FIRST", "ForeverAtlas.lua", File("token-one", Brannoc)), null),
                    new(0, Write(root, "SECOND", "ForeverAtlas.lua", File("token-one", Brannoc)), null),
                    new(0, Write(root, "THIRD", "ForeverAtlas.lua", File("token-two", Brannoc)), null),
                    new(0, Write(root, "FIRST", "AltsForever.lua", "AltsForeverDB = {}"), Guid.NewGuid())
                ]
            };

            var characters = await AddonCharacter.ReadConfigured(settings, TestContext.Current.CancellationToken);

            characters.Select(character => character.Id).ShouldEqual(
            [
                CharacterId.For(_workspace, "token-one", ForeverAtlasSavedVariablesNormalizer.SourceKeyFor("Mirefall:Brannoc")).Value,
                CharacterId.For(_workspace, "token-two", ForeverAtlasSavedVariablesNormalizer.SourceKeyFor("Mirefall:Brannoc")).Value
            ]);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void should_never_print_or_serialize_the_key()
    {
        var character = new AddonCharacter(Guid.NewGuid(), "Brannoc", "Mirefall:Brannoc");

        $"{character}".ShouldNotContain("Mirefall");
        JsonSerializer.Serialize(character).ShouldNotContain("Mirefall");
    }

    static string File(string account, string characters) =>
        $$"""ForeverAtlasDB = { accountToken = "{{account}}", characters = { {{characters}} } }""";

    static string Write(DirectoryInfo root, string account, string file, string content)
    {
        var path = Path.Combine("_classic_", "WTF", "Account", account, "SavedVariables", file);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root.FullName, path))!);
        System.IO.File.WriteAllText(Path.Combine(root.FullName, path), content);
        return path;
    }
}
