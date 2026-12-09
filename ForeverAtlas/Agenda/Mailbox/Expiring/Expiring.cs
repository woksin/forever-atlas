using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Staleness;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.Mailbox.Expiring;

/// <summary>
/// The mail rows with attachments or money that an import last observed for one character. The inbox is a
/// snapshot: a replacement is a whole new list, because row positions are not identities.
/// </summary>
[ReadModel]
public record CharacterObservedMail(
    CharacterId Id,
    WorkspaceId WorkspaceId,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedMailExpiry> Mails)
{
    public static CharacterObservedMail? Reduce(WorkspaceItemRemoved removed, CharacterObservedMail? current) => null;
    public static CharacterObservedMail? Reduce(CharacterRemovedWithWorkspace removed, CharacterObservedMail? current) => null;

    public string? Source { get; init; }
    public bool? AttachedMoneyComplete { get; init; }

    public static CharacterObservedMail Reduce(CharacterObserved observed, CharacterObservedMail? current, EventContext context) =>
        current ?? new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, SectionCompleteness.Unknown, null, []);

    public static CharacterObservedMail? Reduce(MailExpiriesObserved observed, CharacterObservedMail? current) =>
        current is null || !SectionProvenanceMerge.ShouldReplace(current.Completeness == SectionCompleteness.Unknown && current.ObservedAt is null ? null : current.Completeness,
            current.ObservedAt, current.Source, observed.Completeness, observed.ObservedAt, observed.Source)
            ? current
            : current with
            {
                Completeness = observed.Completeness,
                ObservedAt = observed.ObservedAt,
                Source = observed.Source,
                AttachedMoneyComplete = observed.AttachedMoneyComplete,
                Mails = observed.Completeness == SectionCompleteness.Unknown ? [] : observed.Mails
            };
}

/// <summary>
/// The earliest known mail expiry of one character, with the age of the snapshot it comes from. Mail leaves the
/// mailbox when it is collected, deleted or expires, none of which the addon sees until the mailbox is opened again.
/// </summary>
[ReadModel]
public record AgendaMailExpiry(
    WorkspaceId WorkspaceId,
    CharacterId CharacterId,
    DateTimeOffset EarliestExpiresAt,
    DateTimeOffset ObservedAt,
    int MailCount,
    bool HasCashOnDelivery,
    SectionCompleteness Completeness,
    bool IsStale)
{
    static readonly TimeSpan _reevaluateEvery = TimeSpan.FromMinutes(1);

    public static ISubject<IEnumerable<AgendaMailExpiry>> MailExpiriesInWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        Observable.CombineLatest(
                LinkedObservations.ObserveInWorkspace(workspaceId, rm,
                    rm.Observe<CharacterObservedMail>(mail => mail.WorkspaceId == workspaceId), row => row.Id,
                    (id, rows) => LinkedObservations.Latest(rows, row => row.ObservedAt) is { } latest ? latest with { Id = id } : null),
                Observable.Timer(TimeSpan.Zero, _reevaluateEvery),
                (observed, _) => MailExpiryRules.ToAgenda(observed, clock.GetUtcNow()))
            .AsLiveQuery();
}

/// <summary>
/// Decides what an observed mailbox says about expiry at a given moment.
/// </summary>
public static class MailExpiryRules
{
    // A mailbox is only worth trusting for this long without being opened again: mail may have been collected,
    // and a returned item or new mail changes the earliest expiry.
    public static readonly TimeSpan StaleAfter = StalenessLimits.Mailbox;

    public static IEnumerable<AgendaMailExpiry> ToAgenda(IEnumerable<CharacterObservedMail> observed, DateTimeOffset now) =>
        [.. observed.Select(character => ToAgenda(character, now)).OfType<AgendaMailExpiry>()];

    // Stale when the snapshot is older than the window allows, or the expiry it names has already passed (the mail
    // may be gone or returned to sender; whether Forever returns it is unverified).
    public static bool IsStale(DateTimeOffset earliestExpiresAt, DateTimeOffset observedAt, DateTimeOffset now) =>
        earliestExpiresAt <= now || now - observedAt > StaleAfter;

    static AgendaMailExpiry? ToAgenda(CharacterObservedMail character, DateTimeOffset now)
    {
        if (character.ObservedAt is not { } observedAt || character.Completeness == SectionCompleteness.Unknown)
        {
            return null;
        }

        var dated = character.Mails.Where(mail => mail.ExpiresAt is not null && (mail.Attachments > 0 || mail.MoneyCopper > 0 || mail.AttachedMoneyCopper > 0)).ToArray();
        if (dated.Length == 0)
        {
            return null;
        }

        var earliest = dated.Min(mail => mail.ExpiresAt!.Value);
        return new AgendaMailExpiry(
            character.WorkspaceId,
            character.Id,
            earliest,
            observedAt,
            dated.Length,
            dated.Any(mail => mail.CashOnDelivery),
            character.Completeness,
            IsStale(earliest, observedAt, now));
    }
}
