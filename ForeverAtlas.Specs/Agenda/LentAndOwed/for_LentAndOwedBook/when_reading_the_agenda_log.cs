using Cratis.Chronicle.Events;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Agenda.LentAndOwed;
using ForeverAtlas.Agenda.LentAndOwed.Closing;
using ForeverAtlas.Agenda.LentAndOwed.Listing;
using ForeverAtlas.Agenda.LentAndOwed.Recording;
using ForeverAtlas.Agenda.LentAndOwed.Reopening;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Agenda.LentAndOwed.for_LentAndOwedBook;

public class when_reading_the_agenda_log
{
    static readonly DateTimeOffset Now = new(2030, 5, 7, 10, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly LentAndOwedId _entry = new(Guid.NewGuid());
    static readonly LentAndOwedTerms Terms = new(LoanDirection.Borrowed, new("Quill"), LoanKind.Favour,
        null, null, null, null, new("Craft a bag"), null, new("Private note"));

    [Theory]
    [InlineData(null, LoanReminder.None)]
    [InlineData("2030-05-11", LoanReminder.None)]
    [InlineData("2030-05-10", LoanReminder.DueSoon)]
    [InlineData("2030-05-07", LoanReminder.DueSoon)]
    [InlineData("2030-05-06", LoanReminder.Overdue)]
    public void should_age_the_entry_and_distinguish_due_dates(string? due, LoanReminder expected)
    {
        var book = LentAndOwedBook.Reduce(new LentAndOwedRecorded(_workspace, _entry,
            Terms with { ReturnBy = due is null ? null : new(due) }), null, At(Now.AddDays(-5)));

        var log = LentAndOwedLog.Present(book, Now);

        var row = log.Open.Single();
        row.Entry.Id.ShouldEqual(_entry);
        row.AgeDays.ShouldEqual(5);
        row.Reminder.ShouldEqual(expected);
        log.Closed.ShouldBeEmpty();
    }

    [Fact]
    public void should_expire_a_closed_entry_at_90_days_and_not_resurrect_it_on_replay()
    {
        var closedAt = Now.AddDays(-90);
        var recorded = LentAndOwedBook.Reduce(new LentAndOwedRecorded(_workspace, _entry, Terms), null, At(closedAt.AddDays(-7)));
        var closed = LentAndOwedBook.Reduce(new LentAndOwedClosed(_workspace, _entry, LoanResolution.Forgiven), recorded, At(closedAt));
        var reopened = LentAndOwedBook.Reduce(new LentAndOwedReopened(_workspace, _entry), closed, At(Now));

        var stillRetained = LentAndOwedLog.Present(closed, Now.AddTicks(-1));
        var expired = LentAndOwedLog.Present(closed, Now);

        stillRetained.Open.ShouldBeEmpty();
        stillRetained.Closed.Single().Resolution.ShouldEqual(LoanResolution.Forgiven);
        expired.Open.ShouldBeEmpty();
        expired.Closed.ShouldBeEmpty();
        reopened!.Entries.ShouldBeEmpty();
    }

    [Fact]
    public async Task should_not_return_another_workspaces_entries()
    {
        var other = WorkspaceId.New();
        var otherBook = LentAndOwedBook.Reduce(new LentAndOwedRecorded(other, _entry, Terms), null, At(Now));
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<WorkspaceContents>(_workspace.Value).Returns(Task.FromResult<WorkspaceContents?>(new(_workspace, false, [], [])));
        models.GetInstanceById<LentAndOwedBook>(_workspace.Value).Returns(Task.FromResult<LentAndOwedBook?>(otherBook));

        var log = await LentAndOwedLog.LentAndOwedInWorkspace(_workspace, models, TimeProvider.System);

        log.Open.ShouldBeEmpty();
        log.Closed.ShouldBeEmpty();
    }

    EventContext At(DateTimeOffset instant) => EventContext.EmptyWithEventSourceId(_workspace) with { Occurred = instant };
}
