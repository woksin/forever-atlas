using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Professions.Pace;
using ForeverAtlas.Recap.Gains;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Professions.Pace.for_SkillPace;

public class when_professions_have_two_import_sources : Specification
{
    SkillPace _pace = null!;

    void Because()
    {
        var workspace = WorkspaceId.New();
        var id = CharacterId.New();
        var first = new DateTimeOffset(2031, 6, 1, 0, 0, 0, TimeSpan.Zero);
        var last = first.AddDays(1);
        var earlier = new ProfessionsSection(SectionCompleteness.Partial, first, [new("alchemy", 20, 75, [])], "first-import");
        var later = new ProfessionsSection(SectionCompleteness.Partial, last, [new("alchemy", 25, 75, [])], "second-import");
        CharacterDetail character = new(id, workspace, "Mage", null, null, null, null, GameRegion.Unknown, GameRuleset.Unknown, last, false, [],
            Professions: later, Sources: new([], [later, earlier], [], []));
        ProfessionObservationHistory history = new(id, workspace, [new(first, [new("alchemy", "Alchemy", 20)]), new(last, [new("alchemy", "Alchemy", 25)])], []);

        _pace = SkillPaceCalculation.Build([character], [history], []).Single();
    }

    [Fact] void should_report_mixed_sources_instead_of_a_pace_or_target_date() =>
        (_pace.HasMixedSources, _pace.Professions.Count).ShouldEqual((true, 0));
}
