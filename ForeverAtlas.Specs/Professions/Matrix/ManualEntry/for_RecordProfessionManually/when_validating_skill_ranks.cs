using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Matrix.ManualEntry;

namespace ForeverAtlas.Specs.Professions.Matrix.ManualEntry.for_RecordProfessionManually;

public class when_validating_skill_ranks : Specification
{
    [Theory]
    [InlineData(0, null)]
    [InlineData(300, 300)]
    public void should_allow_an_omitted_maximum_or_one_equal_to_the_skill(int skill, int? maximum)
    {
        var command = new RecordProfessionManually(CharacterId.New(), new("alchemy"), new(skill),
            maximum is { } rank ? new(rank) : null);

        new RecordProfessionManuallyValidator().Validate(command).Errors.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10_001)]
    public void should_reject_a_skill_outside_the_range(int skill)
    {
        var command = new RecordProfessionManually(CharacterId.New(), new("alchemy"), new(skill), null);

        new RecordProfessionManuallyValidator().Validate(command).Errors
            .ShouldContain(error => error.PropertyName == nameof(command.Skill));
    }

    [Fact]
    public void should_reject_a_maximum_below_the_skill()
    {
        var command = new RecordProfessionManually(CharacterId.New(), new("alchemy"), new(300), new(299));

        new RecordProfessionManuallyValidator().Validate(command).Errors
            .ShouldContain(error => error.PropertyName == nameof(command.MaxSkill));
    }
}
