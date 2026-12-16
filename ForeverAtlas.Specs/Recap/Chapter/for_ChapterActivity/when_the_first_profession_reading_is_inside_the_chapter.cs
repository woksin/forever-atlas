using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Recap.Chapter;
using ForeverAtlas.Recap.Gains;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Recap.Chapter.for_ChapterActivity;

public class when_the_first_profession_reading_is_inside_the_chapter : Specification
{
    ChapterSpan _span = null!;
    ChapterProgress _progress = null!;
    ChapterRecap _recap = null!;

    void Establish()
    {
        var at = DateTimeOffset.Parse("2026-04-01T15:00:00Z");
        _span = ChapterSpan.Parse("2026-04-01", "2026-04-02", "UTC", at.AddDays(1))!;
        var id = CharacterId.New();
        var workspace = WorkspaceId.New();
        CharacterDetail character = new(id, workspace, "Mage", null, null, null, null, "eu", "forever", at, false, []);
        ProfessionObservationHistory history = new(id, workspace,
            [new(at, [new("alchemy", "Alchemy", 50), new("cooking", "Cooking", 0)]), new(at.AddDays(1), [new("cooking", "Cooking", 12)])], []);
        _progress = new(_span, [character], [], [], [history], [], []);
    }

    void Because() => _recap = ChapterActivity.Build(_span, [], [], _progress, null, []);

    [Fact]
    void should_not_treat_the_first_reading_as_an_increase_from_zero() =>
        _recap.Professions.Single(row => row.Profession == "Alchemy").SkillGained.ShouldBeNull();

    [Fact]
    void should_treat_a_recorded_zero_as_an_actual_baseline() =>
        _recap.Professions.Single(row => row.Profession == "Cooking").SkillGained.ShouldEqual(12L);
}
