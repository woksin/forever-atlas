using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Mailbox.Expiring;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.Mailbox.Waiting;

/// <summary>Observed claimable inbox money, not a balance or a ledger entry.</summary>
[ReadModel]
public record MailboxGold(CharacterId CharacterId, long Copper, DateTimeOffset ObservedAt, DateTimeOffset? SoonestExpiry, bool Partial)
{
    public static ISubject<IEnumerable<MailboxGold>> GoldForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels models, TimeProvider clock) =>
        models.Observe<CharacterObservedMail>(mail => mail.WorkspaceId == workspaceId && mail.Id == characterId)
            .Select(mail => Summarize(mail, clock.GetUtcNow())).AsLiveQuery();

    internal static IEnumerable<MailboxGold> Summarize(IEnumerable<CharacterObservedMail> mail, DateTimeOffset now) =>
        mail.Select(row => Reading(row, now)).OfType<MailboxGold>();

    static MailboxGold? Reading(CharacterObservedMail mail, DateTimeOffset now)
    {
        if (mail.ObservedAt is not { } at || at > now || mail.Completeness == SectionCompleteness.Unknown) return null;
        var funded = mail.Mails.Where(row => row.AttachedMoneyCopper > 0 && row.HasValidAttachedMoney()).ToArray();
        if (funded.Length == 0 && mail.AttachedMoneyComplete != true) return null;
        return new(CharacterId: mail.Id, Copper: funded.Sum(row => (long)row.AttachedMoneyCopper!.Value), ObservedAt: at,
            SoonestExpiry: funded.Min(row => row.ExpiresAt), Partial: mail.AttachedMoneyComplete != true);
    }
}
