using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Characters.Roster.Detail.when_a_later_export_reports_a_different_ruleset;

public class when_a_later_export_reports_a_different_ruleset : Specification
{
    readonly ReadModelScenario<CharacterDetail> _scenario = new();
    readonly CharacterId _character = CharacterId.New();
    CharacterDetail _detail = null!;

    void Establish()
    {
        var at = new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
        var first = new CharacterObserved(WorkspaceId.New(), ImportBatchId.New(), "fixture-account", "fixture-key", "Fixture Mage", "Mage", "Human",
            35, "Alliance", GameRegion.Unknown, "PvE", at, false);
        _scenario.Given.ForEventSource(_character).Events(first,
            first with { ImportBatchId = ImportBatchId.New(), ObservedAt = at.AddHours(1), Ruleset = new("PvP") });
    }

    void Because() => _detail = _scenario.InstanceForEventSourceId(_character)!;

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_keep_the_first_known_ruleset() => _detail.Ruleset.Value.ShouldEqual("PvE");

    [Fact]
    public void should_show_the_conflicting_ruleset() => _detail.ConflictingRuleset!.Value.ShouldEqual("PvP");
}
