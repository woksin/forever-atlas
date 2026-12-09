using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Mailbox.Expiring;

namespace ForeverAtlas.Specs.Agenda.Mailbox.for_MailExpiryRules;

public class when_reading_an_observed_mailbox : Specification
{
    static readonly DateTimeOffset _observed = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    AgendaMailExpiry[] _fresh = [];
    AgendaMailExpiry[] _old = [];
    AgendaMailExpiry[] _withoutDates = [];

    static CharacterObservedMail Mailbox(params ObservedMailExpiry[] mails) =>
        new(new(Guid.NewGuid()), new(Guid.NewGuid()), SectionCompleteness.Complete, _observed, mails);

    void Because()
    {
        var mailbox = Mailbox(
            new(_observed.AddDays(20), 1, null, false, null),
            new(_observed.AddDays(5), 0, 100, true, 50),
            new(null, 2, null, false, null),
            new(_observed.AddDays(1), 0, null, false, null));
        _fresh = [.. MailExpiryRules.ToAgenda([mailbox], _observed.AddHours(1))];
        _old = [.. MailExpiryRules.ToAgenda([mailbox], _observed.AddDays(4))];
        _withoutDates = [.. MailExpiryRules.ToAgenda([Mailbox(new ObservedMailExpiry(null, 1, null, false, null))], _observed)];
    }

    [Fact] public void should_report_the_earliest_expiry_of_mail_with_attachments_or_money() => _fresh.Single().EarliestExpiresAt.ShouldEqual(_observed.AddDays(5));
    [Fact] public void should_not_count_mail_without_a_readable_expiry_or_without_contents() => _fresh.Single().MailCount.ShouldEqual(2);
    [Fact] public void should_flag_cash_on_delivery() => _fresh.Single().HasCashOnDelivery.ShouldBeTrue();
    [Fact] public void should_trust_a_recent_snapshot() => _fresh.Single().IsStale.ShouldBeFalse();
    [Fact] public void should_mark_an_old_snapshot_stale() => _old.Single().IsStale.ShouldBeTrue();
    [Fact] public void should_show_nothing_when_no_expiry_is_known() => _withoutDates.ShouldBeEmpty();
}
