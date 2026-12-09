using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.Mailbox.Sent;

/// <summary>A retained send to an owned character whose inbox has not been observed since. Not evidence of delivery.</summary>
[ReadModel]
public record AgendaSentMail
{
    public required string RecordId { get; init; }
    public required CharacterId SenderId { get; init; }
    public required CharacterId RecipientId { get; init; }
    public required CharacterName RecipientName { get; init; }
    public required DateTimeOffset SentAt { get; init; }
    public DateTimeOffset? LastInboxObservedAt { get; init; }
    public required long ItemCount { get; init; }
    public required SentMoneyCopper MoneyCopper { get; init; }

    static readonly TimeSpan _reevaluateEvery = TimeSpan.FromMinutes(1);

    public static ISubject<IEnumerable<AgendaSentMail>> SentMailInWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        Observable.CombineLatest(
                rm.Observe<CharacterOutgoingMail>(mail => mail.WorkspaceId == workspaceId),
                rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
                Observable.Timer(TimeSpan.Zero, _reevaluateEvery),
                (logs, characters, _) => SentMailRules.Compose(logs, characters, clock.GetUtcNow()))
            .AsLiveQuery();
}

internal static class SentMailRules
{
    internal static IEnumerable<AgendaSentMail> Compose(IEnumerable<CharacterOutgoingMail> logs, IEnumerable<CharacterDetail> characters, DateTimeOffset now)
    {
        var roster = characters.ToDictionary(character => character.Id);
        var recipients = new OutgoingMailRecipients(roster.Values);
        return logs.Where(log => roster.ContainsKey(log.Id))
            .SelectMany(log => FromSender(log, roster[log.Id], recipients, now))
            .OrderByDescending(mail => mail.SentAt).ThenBy(mail => mail.SenderId.Value).ThenBy(mail => mail.RecordId, StringComparer.Ordinal)
            .ToArray();
    }

    static IEnumerable<AgendaSentMail> FromSender(CharacterOutgoingMail log, CharacterDetail sender, OutgoingMailRecipients recipients, DateTimeOffset now)
    {
        foreach (var record in log.RetainedAt(now))
        {
            if (recipients.Find(record, sender) is not { } recipient) continue;

            // A later observation (even partial) ends the check-mail hint; it cannot prove collection.
            // Same-second timestamps cannot establish ordering.
            var inbox = LastInboxObservation(recipient.Mail, now);
            if (inbox > record.SentAt) continue;

            yield return new()
            {
                RecordId = record.RecordId,
                SenderId = sender.Id,
                RecipientId = recipient.Id,
                RecipientName = recipient.Name,
                SentAt = record.SentAt,
                LastInboxObservedAt = inbox,
                ItemCount = record.Items.Sum(item => (long)item.Quantity),
                MoneyCopper = new(record.MoneyCopper)
            };
        }
    }

    static DateTimeOffset? LastInboxObservation(InventorySection? inbox, DateTimeOffset now) =>
        inbox is { Completeness: not SectionCompleteness.Unknown, ObservedAt: { } observedAt } && observedAt <= now ? observedAt : null;
}
