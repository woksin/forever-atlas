extern alias connector;

using System.Text.Json;
using ConnectorSettings = connector::ForeverAtlas.Connector.ConnectorSettings;

namespace ForeverAtlas.Specs.Connector.for_ConnectorSettings;

[PerFactSpecificationLifecycle]
public class when_loading_a_character_to_play : Specification
{
    DirectoryInfo _root = null!;

    void Establish() => _root = Directory.CreateDirectory(Path.Combine(
        OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath(), $"forever-atlas-spec-{Guid.NewGuid():N}"));

    [Theory]
    [InlineData("goals")]
    [InlineData("targets")]
    [InlineData("tooltip-prices")]
    [InlineData("farm-pace")]
    [InlineData("level-splits")]
    public Task should_refuse_a_second_writer_for(string cache) => ShouldRefuse("Aster", new() { [cache] = "export.json" });

    [Theory]
    [InlineData("")]
    [InlineData("As\nter")]
    [InlineData("121 characters")]
    public Task should_refuse_the_name(string name) => ShouldRefuse(name == "121 characters" ? new string('a', 121) : name, []);

    [Fact]
    public async Task should_accept_other_caches_and_switched_off_ones() =>
        (await Load("Aster#2", new() { ["agenda"] = "agenda.json", ["goals"] = null })).PlayCharacter.ShouldEqual("Aster#2");

    async Task ShouldRefuse(string name, Dictionary<string, string?> inputs) =>
        (await Catch.Exception(async () => await Load(name, inputs))).ShouldBeOfExactType<InvalidDataException>();

    async Task<ConnectorSettings> Load(string playCharacter, Dictionary<string, string?> cacheRefreshInputs)
    {
        var path = Path.Combine(_root.FullName, "connector.json");
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(new { playCharacter, cacheRefreshInputs }), TestContext.Current.CancellationToken);
        return await ConnectorSettings.Load(path, TestContext.Current.CancellationToken);
    }

    void Destroy() => _root.Delete(recursive: true);
}
