using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.OutgoingMail.Transit;

/// <summary>Retained successful sends from one character, deduplicated across imports by the addon's record ID.</summary>
[ReadModel]
public record CharacterOutgoingMail
{
    public required CharacterId Id { get; init; }
    public required WorkspaceId WorkspaceId { get; init; }
    public required DateTimeOffset ObservedAt { get; init; }
    public required ObservedOutgoingMail[] Records { get; init; }

    public static CharacterOutgoingMail Reduce(OutgoingMailObserved observed, CharacterOutgoingMail? current, EventContext context)
    {
        var observedAt = current is not null && current.ObservedAt > observed.ObservedAt ? current.ObservedAt : observed.ObservedAt;
        var cutoff = observedAt - ExportedOutgoingMail.Retention;
        var records = (current?.Records ?? []).Concat(observed.Records).Where(record => record.SentAt >= cutoff)
            .DistinctBy(record => record.RecordId, StringComparer.Ordinal)
            .OrderBy(record => record.SentAt).ThenBy(record => record.RecordId, StringComparer.Ordinal)
            .TakeLast(ExportedOutgoingMail.MaximumRecords).ToArray();
        return new()
        {
            Id = new CharacterId(Guid.Parse(context.EventSourceId.Value)),
            WorkspaceId = observed.WorkspaceId,
            ObservedAt = observedAt,
            Records = records
        };
    }

    public static CharacterOutgoingMail? Reduce(WorkspaceItemRemoved removed, CharacterOutgoingMail? current) => null;
    public static CharacterOutgoingMail? Reduce(CharacterRemovedWithWorkspace removed, CharacterOutgoingMail? current) => null;

    internal IEnumerable<ObservedOutgoingMail> RetainedAt(DateTimeOffset now) =>
        Records.Where(record => record.SentAt >= now - ExportedOutgoingMail.Retention && record.SentAt <= now);

    internal ExportedOutgoingMail? ExportAt(DateTimeOffset now)
    {
        var records = RetainedAt(now).ToArray();
        return records.Length == 0 ? null : new(ExportedOutgoingMail.CurrentVersion, SectionCompleteness.Partial, ObservedAt, records);
    }
}

/// <summary>Observed sends not superseded by a later complete recipient inbox snapshot. Not available stock.</summary>
[ReadModel]
public record InTransitMail
{
    public required OutgoingMailRecordId RecordId { get; init; }
    public required CharacterId SenderId { get; init; }
    public required string SenderName { get; init; }
    public CharacterId? RecipientId { get; init; }
    public required string RecipientName { get; init; }
    public string? RecipientRealm { get; init; }
    public required DateTimeOffset SentAt { get; init; }
    public required IEnumerable<InTransitItem> Items { get; init; }

    public static ISubject<IEnumerable<InTransitMail>> MailInTransitForWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        Observable.CombineLatest(
                rm.Observe<CharacterOutgoingMail>(mail => mail.WorkspaceId == workspaceId),
                rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
                Observable.Timer(TimeSpan.Zero, TimeSpan.FromHours(1)),
                (logs, characters, _) => InTransitMailRules.Compose(logs, characters, clock.GetUtcNow()))
            .AsLiveQuery();
}

public record InTransitItem(int ItemId, long Quantity);

static class InTransitMailRules
{
    internal static IEnumerable<InTransitMail> Compose(IEnumerable<CharacterOutgoingMail> logs, IEnumerable<CharacterDetail> characters, DateTimeOffset now)
    {
        var roster = characters.ToDictionary(character => character.Id);
        var recipients = new OutgoingMailRecipients(roster.Values);
        return logs.Where(log => roster.ContainsKey(log.Id))
            .SelectMany(log => FromSender(log, roster[log.Id], recipients, now))
            .OrderByDescending(mail => mail.SentAt).ThenBy(mail => mail.RecordId.Value, StringComparer.Ordinal).ToArray();
    }

    static IEnumerable<InTransitMail> FromSender(CharacterOutgoingMail log, CharacterDetail sender,
        OutgoingMailRecipients recipients, DateTimeOffset now)
    {
        foreach (var record in log.RetainedAt(now).Where(record => record.Items.Length > 0))
        {
            var recipient = recipients.Find(record, sender);
            if (SupersededByInbox(record.SentAt, recipient?.Mail, now)) continue;

            var items = record.Items.GroupBy(item => item.ItemId)
                .Select(group => new InTransitItem(group.Key, group.Sum(item => (long)item.Quantity))).ToArray();
            yield return new()
            {
                RecordId = new(record.RecordId),
                SenderId = sender.Id,
                SenderName = sender.Name.Value,
                RecipientId = recipient?.Id,
                RecipientName = record.RecipientName,
                RecipientRealm = record.RecipientRealm,
                SentAt = record.SentAt,
                Items = items
            };
        }
    }

    // Login or a partial inbox is not a mailbox refresh. No per-message delivery ID is available.
    static bool SupersededByInbox(DateTimeOffset sentAt, InventorySection? inbox, DateTimeOffset now) =>
        inbox is { Completeness: SectionCompleteness.Complete, ObservedAt: { } observedAt } && observedAt > sentAt && observedAt <= now;
}

/// <summary>Resolves a recorded address only when a single compatible character in the workspace matches it.</summary>
internal sealed class OutgoingMailRecipients(IEnumerable<CharacterDetail> characters)
{
    readonly ILookup<(string Name, string? Realm, bool IsDemo), CharacterDetail> _addresses = characters.ToLookup(character =>
        Address(character.Name.Value, character.ClientBuild?.NormalizedRealm ?? character.ClientBuild?.Realm, character.IsDemo));

    internal CharacterDetail? Find(ObservedOutgoingMail record, CharacterDetail sender)
    {
        var address = Address(record.RecipientName, record.RecipientRealm, sender.IsDemo);
        if (address.Realm is null) return null;
        var matches = _addresses[address].Where(character =>
            Compatible(sender.Region.Value, character.Region.Value) && Compatible(sender.Ruleset.Value, character.Ruleset.Value))
            .Take(2).ToArray();
        return matches.Length == 1 ? matches[0] : null;
    }

    static bool Compatible(string source, string recipient) => source == recipient || source == "Unknown" || recipient == "Unknown";

    static (string Name, string? Realm, bool IsDemo) Address(string name, string? realm, bool isDemo) =>
        (name.ToUpperInvariant(), realm?.Replace(" ", string.Empty, StringComparison.Ordinal).ToUpperInvariant(), isDemo);
}
