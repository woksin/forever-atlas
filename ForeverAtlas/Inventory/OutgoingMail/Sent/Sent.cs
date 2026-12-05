using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.OutgoingMail.Sent;

/// <summary>
/// Retained successful sends of one character for period summaries. Only sends the addon recorded are here, within the
/// retention window and per-character limit; <paramref name="ObservedAt"/> is the latest time the log was read.
/// </summary>
[ReadModel]
public record SentMailLog(
    CharacterId SenderId,
    string SenderName,
    DateTimeOffset ObservedAt,
    int RetentionDays,
    int MaximumRecords,
    IEnumerable<SentMailRecord> Records)
{
    public static ISubject<IEnumerable<SentMailLog>> SentMailInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        Observable.CombineLatest(
            rm.Observe<CharacterOutgoingMail>(mail => mail.WorkspaceId == workspaceId),
            rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
            (logs, characters) =>
            {
                var names = characters.ToDictionary(character => character.Id, character => character.Name.Value);
                return logs.Where(log => names.ContainsKey(log.Id)).Select(log => new SentMailLog(
                    log.Id, names[log.Id], log.ObservedAt, (int)ExportedOutgoingMail.Retention.TotalDays, ExportedOutgoingMail.MaximumRecords,
                    log.Records.Select(record => new SentMailRecord(record.SentAt, record.RecipientName, record.RecipientRealm,
                        record.Items.Sum(item => (long)item.Quantity), record.MoneyCopper, record.CodCopper)).ToArray())).ToArray().AsEnumerable();
            }).AsLiveQuery();
}

/// <summary>One send. Money and cash on delivery are in copper and are only what the sender attached; delivery is unconfirmed.</summary>
public record SentMailRecord(DateTimeOffset SentAt, string RecipientName, string? RecipientRealm, long ItemQuantity, long MoneyCopper, long CodCopper);
