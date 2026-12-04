using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;


namespace ForeverAtlas.Specs.Characters.Roster.Detail.when_bank_was_never_observed;

public class when_bank_was_never_observed : Specification
{
    readonly ReadModelScenario<CharacterDetail> _scenario = new();
    readonly CharacterId _character = CharacterId.New();
    CharacterDetail _detail = null!;

    void Establish() => _scenario.Given.ForEventSource(_character).Events(
        new CharacterObserved(WorkspaceId.New(), ImportBatchId.New(), "fixture-account", "fixture-key", "Fixture Mage", null, null,
            null, null, GameRegion.Unknown, GameRuleset.Unknown, new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero), false));

    void Because() => _detail = _scenario.InstanceForEventSourceId(_character)!;

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_not_present_an_empty_bank() => _detail.Bank.ShouldBeNull();
}
