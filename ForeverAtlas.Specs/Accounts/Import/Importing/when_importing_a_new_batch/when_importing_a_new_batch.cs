using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Workspaces;


namespace ForeverAtlas.Specs.Accounts.Import.Importing.when_importing_a_new_batch;

public class when_importing_a_new_batch : Specification
{
    readonly DateTimeOffset _now = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CommandScenario<ImportAccountExport> _scenario = new();
    AccountExport _export = null!;
    CommandResult _result = null!;

    void Establish()
    {
        _export = DemoAccountFixture.Build(_now);
        _export = _export with { Characters = [_export.Characters.First()] };
    }

    async Task Because() => _result = await _scenario.Execute(new(_workspace, _export));

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_accept_the_import() => _result.ShouldBeSuccessful();

    [Fact]
    public Task should_append_the_batch_on_its_stream() => _scenario.ShouldHaveAppendedEvent<ImportAccountExport, AccountExportImported>(
        ImportBatchId.For(_workspace, _export.BatchId), fact => fact.WorkspaceId == _workspace && fact.CharacterCount == 1 && !fact.IsDemo);

    [Fact]
    public Task should_append_the_character_on_its_stream() => _scenario.ShouldHaveAppendedEvent<ImportAccountExport, CharacterObserved>(
        CharacterId.For(_workspace, _export.AccountAlias, _export.Characters.First().SourceCharacterKey), fact => fact.Name.Value == "Demo Aster");

    [Fact]
    public void should_record_the_batch_then_the_character_and_its_sections() => _scenario.AppendedEvents
        .Select(fact => fact.Event.Content.GetType()).ToArray().ShouldEqual(new[]
        {
            typeof(AccountExportImported), typeof(CharacterObserved), typeof(InventorySectionObserved), typeof(InventorySectionObserved),
            typeof(EquipmentObserved), typeof(ProfessionsObserved), typeof(CurrencyObserved),
            typeof(QuestStateObserved), typeof(ReputationObserved), typeof(AttunementStateObserved)
        });
}
