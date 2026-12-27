using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.NightPicker;
using ForeverAtlas.Groups.NightPicker.Answering;
using ForeverAtlas.Groups.NightPicker.Choosing;
using ForeverAtlas.Groups.NightPicker.Proposing;
using ForeverAtlas.Specs.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Groups.NightPicker.for_AnswerRaidNight;

public class when_updating_an_answer : Specification
{
    static readonly DateOnly _date = new(2027, 1, 8);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly RaidNightPollId _poll = new(Guid.NewGuid());
    readonly GroupMemberId _member = new(Guid.NewGuid());

    [Fact]
    public async Task should_record_a_replacement_even_after_a_date_was_chosen()
    {
        using var members = new PrivateMembersStore();
        await using var scenario = GivenAnsweredPoll(members);

        var result = await scenario.Execute(new(_workspace, _poll, _member, _date, RaidNightAnswer.Maybe), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<AnswerRaidNight, RaidNightAnswered>(_workspace, answer =>
            answer.PollId == _poll && answer.MemberId == _member && answer.Date == _date && answer.Answer == RaidNightAnswer.Maybe);
    }

    [Fact]
    public async Task should_not_append_the_same_answer_again()
    {
        using var members = new PrivateMembersStore();
        await using var scenario = GivenAnsweredPoll(members);

        var result = await scenario.Execute(new(_workspace, _poll, _member, _date, RaidNightAnswer.Yes), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Theory]
    [InlineData(true, RaidNightAnswer.Maybe, nameof(AnswerRaidNight.MemberId))]
    [InlineData(false, (RaidNightAnswer)99, nameof(AnswerRaidNight.Answer))]
    public async Task should_refuse_a_retired_member_or_an_unknown_answer(bool retired, RaidNightAnswer answer, string rejectedMember)
    {
        using var members = new PrivateMembersStore();
        await using var scenario = GivenAnsweredPoll(members);
        if (retired) members.Store.Retire(_workspace.Value, [_member], DateTimeOffset.UnixEpoch);

        var result = await scenario.Execute(new(_workspace, _poll, _member, _date, answer), TestContext.Current.CancellationToken);

        result.ValidationResults.ShouldContain(validation => validation.Reason == ValidationResultReason.Rule &&
            validation.Members.Contains(rejectedMember, StringComparer.OrdinalIgnoreCase));
        await scenario.ShouldNotHaveAppendedEvents();
    }

    CommandScenario<AnswerRaidNight> GivenAnsweredPoll(PrivateMembersStore members)
    {
        var scenario = new CommandScenario<AnswerRaidNight>();
        members.ConfigureCommands(scenario.Services);
        members.Store.Add(_workspace.Value, _member, "Kari", DateTimeOffset.UnixEpoch);
        scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Home"), false),
            new RaidNightsProposed(_workspace, _poll, [_date, _date.AddDays(1)]), new RaidNightAnswered(_workspace, _poll, _member, _date, RaidNightAnswer.Yes),
            new RaidNightChosen(_workspace, _poll, _date));
        return scenario;
    }
}
