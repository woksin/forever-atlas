extern alias connector;

using System.Text.Json;
using CleanupReceiptStore = connector::ForeverAtlas.Connector.CleanupReceiptStore;
using ConnectorSettings = connector::ForeverAtlas.Connector.ConnectorSettings;

namespace ForeverAtlas.Specs.Connector.for_CleanupReceiptStore;

public class when_clearing_the_pairing_of_an_erased_workspace : Specification
{
    DirectoryInfo _root = null!;
    ConnectorSettings _settings = null!;
    string _config = null!;
    string _content = null!;

    async Task Establish()
    {
        _root = Directory.CreateDirectory(Path.Combine(
            OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath(), $"forever-atlas-spec-{Guid.NewGuid():N}"));
        _config = Path.Combine(_root.FullName, "connector.json");
        _settings = new() { WorkspaceId = Guid.NewGuid(), PlayCharacter = "Aster" };
        await File.WriteAllTextAsync(_config, JsonSerializer.Serialize(_settings, ConnectorSettings.Json));
    }

    async Task Because()
    {
        await new CleanupReceiptStore(_settings, _config).ClearPairing(new(_settings.WorkspaceId, Guid.NewGuid(), 0, 0), removeKey: false, CancellationToken.None);
        _content = await File.ReadAllTextAsync(_config);
    }

    [Fact] public void should_forget_the_character_to_play() => _content.ShouldNotContain("Aster");

    void Destroy() => _root.Delete(recursive: true);
}
