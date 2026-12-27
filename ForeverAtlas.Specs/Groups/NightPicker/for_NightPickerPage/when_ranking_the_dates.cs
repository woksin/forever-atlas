using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.NightPicker;
using ForeverAtlas.Groups.NightPicker.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Groups.NightPicker.for_NightPickerPage;

public class when_ranking_the_dates : Specification
{
    static readonly DateOnly _first = new(2027, 1, 8);
    static readonly DateOnly _second = _first.AddDays(1);
    readonly GroupMemberId _kari = new(Guid.NewGuid());
    readonly GroupMemberId _ola = new(Guid.NewGuid());
    readonly GroupMemberId _ari = new(Guid.NewGuid());

    [Fact]
    public void should_return_all_tied_dates_with_the_most_yes_then_most_maybe()
    {
        var third = _second.AddDays(1);
        var fourth = third.AddDays(1);
        var row = View([_first, _second, third, fourth],
            [new(_kari, _first, RaidNightAnswer.Yes), new(_ola, _first, RaidNightAnswer.Maybe), new(_ari, _first, RaidNightAnswer.No),
             new(_kari, _second, RaidNightAnswer.Yes), new(_ola, _second, RaidNightAnswer.Maybe),
             new(_kari, third, RaidNightAnswer.Yes), new(_kari, fourth, RaidNightAnswer.Maybe), new(_ola, fourth, RaidNightAnswer.Maybe)]);

        row.BestDates.ShouldEqual([_first, _second]);
    }

    [Fact]
    public void should_keep_missing_answers_separate_from_no_and_not_recommend_a_date_without_support()
    {
        var row = View([_first, _second], [new(_kari, _first, RaidNightAnswer.No)]);

        row.BestDates.ShouldBeEmpty();
        row.Dates.Select(date => (date.No, date.NotAnswered)).ShouldEqual([(1, 2), (0, 3)]);
    }

    [Fact]
    public void should_not_count_a_forgotten_members_answer_in_the_totals_or_recommendation()
    {
        var forgotten = new GroupMemberId(Guid.NewGuid());
        var row = View([_first, _second], [new(forgotten, _first, RaidNightAnswer.Yes), new(_ola, _second, RaidNightAnswer.Maybe)]);

        row.Dates[0].Yes.ShouldEqual(0);
        row.Dates[0].NotAnswered.ShouldEqual(3);
        row.BestDates.ShouldEqual([_second]);
    }

    RaidNightPollRow View(DateOnly[] dates, RaidNightVote[] answers) => NightPickerPage.View(
        new(WorkspaceId.New(), [new(new(Guid.NewGuid()), dates, answers, null)]),
        [new(_kari, "Kari", 0), new(_ola, "Ola", 0), new(_ari, "Ari", 0)]).Polls.Single();
}
