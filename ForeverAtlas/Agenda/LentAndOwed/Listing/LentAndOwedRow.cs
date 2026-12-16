namespace ForeverAtlas.Agenda.LentAndOwed.Listing;

public enum LoanReminder
{
    None = 0,
    DueSoon = 1,
    Overdue = 2
}

public record LentAndOwedRow(LentAndOwedEntry Entry, int AgeDays, LoanReminder Reminder);
