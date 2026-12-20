using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Deaths.Observing;
using ForeverAtlas.Characters.Deaths.Summary;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Characters.Deaths.Summary.for_DeathSummary;

public class when_comparing_danger_at_the_current_level : Specification
{
    static readonly DateTimeOffset _at = new(2026, 1, 12, 12, 0, 0, TimeSpan.Zero);
    DeathSummary _summary = null!;

    void Because()
    {
        var character = new CharacterDetail(CharacterId.New(), WorkspaceId.New(), "Rowan", null, null, 15, null, "EU", "Hardcore", _at, false, []);
        var alt = character with { Id = CharacterId.New(), Name = "Juniper", Level = 20, Ruleset = "PvE" };
        var history = new CharacterDeaths(character.Id, character.WorkspaceId, _at,
            [new("1", _at, 10, "Forest"), new("2", _at, 19, "Lake"), new("3", _at, 20, "Cave"), new("4", _at, 20, "Cave"),
                new("5", _at, 12), new("6", _at, 15)]);
        var altHistory = new CharacterDeaths(alt.Id, alt.WorkspaceId, _at,
            [new("1", _at, 11, "Cave"), new("2", _at, 13, "Cave")]);
        _summary = DeathSummary.Summarize([character, alt], [history, altHistory], []);
    }

    [Fact] void should_report_tied_zones_from_only_the_characters_own_current_band() =>
        _summary.CurrentBandRisks.Single().Zones.AsEnumerable().ShouldEqual([new("Forest", 1), new("Lake", 1)]);

    [Fact] void should_flag_a_hardcore_character() => _summary.CurrentBandRisks.Single().IsHardcore.ShouldBeTrue();
}
