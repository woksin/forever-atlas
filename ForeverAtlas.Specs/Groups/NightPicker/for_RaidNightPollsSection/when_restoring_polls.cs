using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.NightPicker;
using ForeverAtlas.Groups.NightPicker.Answering;
using ForeverAtlas.Groups.NightPicker.Backup;
using ForeverAtlas.Groups.NightPicker.Choosing;
using ForeverAtlas.Groups.NightPicker.Listing;
using ForeverAtlas.Groups.NightPicker.Proposing;
using ForeverAtlas.Groups.NightPicker.Withdrawing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Groups.NightPicker.for_RaidNightPollsSection;

public class when_restoring_polls : Specification
{
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);
    static readonly DateOnly _first = new(2027, 1, 8);
    static readonly DateOnly _second = _first.AddDays(1);
    readonly WorkspaceId _target = WorkspaceId.New();

    [Fact]
    public async Task should_restore_the_current_answers_and_choice_with_detached_member_ids()
    {
        var source = WorkspaceId.New();
        var poll = new RaidNightPollId(Guid.NewGuid());
        var member = new GroupMemberId(Guid.NewGuid());
        RaidNightPollBook? book = RaidNightPollBook.Reduce(new RaidNightsProposed(source, poll, [_first, _second]), null);
        book = RaidNightPollBook.Reduce(new RaidNightAnswered(source, poll, member, _first, RaidNightAnswer.Yes), book);
        book = RaidNightPollBook.Reduce(new RaidNightChosen(source, poll, _first), book);
        book = RaidNightPollBook.Reduce(new RaidNightAnswered(source, poll, member, _first, RaidNightAnswer.Maybe), book);
        book = RaidNightPollBook.Reduce(new RaidNightAnswered(source, poll, member, _second, RaidNightAnswer.No), book);
        book = RaidNightPollBook.Reduce(new RaidNightAnswerWithdrawn(source, poll, member, _second), book);
        book = RaidNightPollBook.Reduce(new RaidNightChosen(source, poll, _second), book);
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<RaidNightPollBook>(source.Value).Returns(Task.FromResult(book));
        var section = new RaidNightPollsSection(models);
        var captured = (await section.Capture(new(source, [], new HashSet<Guid>(), BackupAudience.PrivateExport, false, _json),
            TestContext.Current.CancellationToken))!.Value;

        var plan = section.Restore(captured, new() { Workspace = _target, Character = _ => null });

        plan.Refusal.ShouldBeNull();
        plan.Events.All(row => row.EventSourceId == _target).ShouldBeTrue();
        var restored = plan.Events.Select(row => row.Event).Aggregate((RaidNightPollBook?)null, Replay)!.Polls.Single();
        restored.Dates.ShouldEqual([_first, _second]);
        restored.ChosenDate.ShouldEqual(_second);
        var answer = restored.Answers.Single();
        (answer.Date, answer.Answer).ShouldEqual((_first, RaidNightAnswer.Maybe));
        (answer.MemberId != member).ShouldBeTrue();
    }

    [Theory]
    [InlineData(2, RaidNightAnswer.No, false)]
    [InlineData(0, (RaidNightAnswer)99, false)]
    [InlineData(0, RaidNightAnswer.No, true)]
    public void should_reject_a_date_outside_the_poll_or_an_unknown_answer(int answerOffset, RaidNightAnswer answer, bool invalidChoice)
    {
        var poll = new RaidNightPollBackup(Guid.NewGuid(), [_first, _second], [new(Guid.NewGuid(), _first.AddDays(answerOffset), answer)],
            invalidChoice ? _second.AddDays(1) : _first);
        var json = JsonSerializer.SerializeToElement(new[] { poll }, _json);

        var plan = new RaidNightPollsSection(null!).Restore(json, new() { Workspace = _target, Character = _ => null });

        plan.Refusal.ShouldNotBeNull();
        plan.Events.ShouldBeEmpty();
    }

    static RaidNightPollBook? Replay(RaidNightPollBook? book, object fact) => fact switch
    {
        RaidNightsProposed proposed => RaidNightPollBook.Reduce(proposed, book),
        RaidNightAnswered answered => RaidNightPollBook.Reduce(answered, book),
        RaidNightChosen chosen => RaidNightPollBook.Reduce(chosen, book),
        _ => throw new InvalidOperationException($"Unexpected event {fact.GetType().Name}."),
    };
}
