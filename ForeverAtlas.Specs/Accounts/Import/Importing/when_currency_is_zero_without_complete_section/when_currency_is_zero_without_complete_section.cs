using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Workspaces;


namespace ForeverAtlas.Specs.Accounts.Import.Importing.when_currency_is_zero_without_complete_section;

public class when_currency_is_zero_without_complete_section : Specification
{
    readonly CommandScenario<ImportAccountExport> _scenario = new();
    AccountExport _export = null!;
    CommandResult _result = null!;

    void Establish()
    {
        _export = DemoAccountFixture.Build(new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero));
        var character = _export.Characters.First();
        _export = _export with { Characters = [character with
        {
            Sections = new(Currency: new(SectionCompleteness.Partial, character.ObservedAt, 0L))
        }] };
    }

    async Task Because() => _result = await _scenario.Execute(new(WorkspaceId.New(), _export));

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_refuse_the_currency_section() => _result.ValidationResults.ShouldContain(result => result.Reason == ValidationResultReason.Rule && result.State is "currency-observation");

    [Fact]
    public Task should_append_nothing() => _scenario.ShouldNotHaveAppendedEvents();
}
