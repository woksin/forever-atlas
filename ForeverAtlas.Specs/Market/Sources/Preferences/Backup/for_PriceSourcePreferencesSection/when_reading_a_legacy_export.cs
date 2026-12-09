using System.Text.Json;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Sources.Preferences.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Market.Sources.Preferences.Backup.for_PriceSourcePreferencesSection;

public class when_reading_a_legacy_export : Specification
{
    const string Refusal = "The price source preferences section is not something Forever Atlas would have exported, so nothing was imported.";
    readonly PriceSourcePreferencesSection _section = new(null!);
    JsonElement _value;
    BackupEntry[] _preview = [];

    void Establish() => _value = JsonDocument.Parse("""{"sources":[{"providerId":"unknown-source","maxAgeHours":48}]}""").RootElement;

    void Because() => _preview = _section.Preview(_value, BackupJson.PreviewSide);

    [Fact]
    public void should_compare_the_ranking_as_one_whole_setting() => _preview.Select(row => row.Key).ShouldEqualInOrder(string.Empty);

    [Fact]
    public void should_refuse_a_source_this_installation_cannot_rank() =>
        _section.Restore(_value, new BackupRestoreContext
        {
            Json = BackupJson.Options,
            Workspace = WorkspaceId.New(),
            Character = _ => null,
            Providers = new MarketProviderRegistry([])
        }).Refusal.ShouldEqual(Refusal);

    [Fact]
    public void should_refuse_when_the_market_sources_are_not_known() =>
        _section.Restore(_value, BackupJson.RestoreContext(WorkspaceId.New(), _ => null)).Refusal.ShouldEqual(Refusal);
}
