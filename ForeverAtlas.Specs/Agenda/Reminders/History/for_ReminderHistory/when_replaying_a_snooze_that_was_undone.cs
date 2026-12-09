using Cratis.Chronicle.Events;
using ForeverAtlas.Agenda.Reminders;
using ForeverAtlas.Agenda.Reminders.Creating;
using ForeverAtlas.Agenda.Reminders.History;
using ForeverAtlas.Agenda.Reminders.Snoozing;
using ForeverAtlas.Agenda.Reminders.Undoing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Listing;

namespace ForeverAtlas.Specs.Agenda.Reminders.History.for_ReminderHistory;

public class when_replaying_a_snooze_that_was_undone : Specification
{
    static readonly DateTimeOffset _due = DateTimeOffset.UnixEpoch.AddDays(1);
    readonly ReminderId _reminder = ReminderId.New();
    ReminderHistory _history = null!;

    void Because()
    {
        EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(_reminder) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };
        var history = ReminderHistory.Reduce(new ReminderCreated(WorkspaceId.New(), null, "Restock", _due), null, At(3));
        history = ReminderHistory.Reduce(new ReminderSnoozed(_due.AddDays(2)), history, At(5));
        history = ReminderHistory.Reduce(new ReminderChangeUndone(_due, null), history, At(8));
        _history = ReminderHistory.Reduce(new StreamChangeUndone(5), history, At(9))!;
    }

    [Fact] void should_keep_an_entry_per_change() => _history.Entries.Select(entry => entry.Id).ShouldEqual([3L, 5L, 8L]);
    [Fact] void should_mark_the_snooze_undone() => _history.Find(5)!.Undone.ShouldBeTrue();
    [Fact] void should_name_the_put_back_entry_as_its_undo() => _history.Find(8)!.UndoOf.ShouldEqual(5L);
    [Fact] void should_leave_the_reminder_unsnoozed() => _history.Current!.SnoozedUntil.ShouldBeNull();
    [Fact] void should_not_offer_the_undone_snooze_again() => _history.AvailabilityOf(_history.Find(5)!, DateTimeOffset.UnixEpoch).ShouldEqual(UndoAvailability.Undone);
    [Fact] void should_offer_the_creation_again() => _history.AvailabilityOf(_history.Find(3)!, DateTimeOffset.UnixEpoch).ShouldEqual(UndoAvailability.Available);
}
