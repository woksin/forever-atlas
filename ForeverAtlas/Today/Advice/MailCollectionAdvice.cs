using System.Security.Cryptography;
using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Mailbox.Sent;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Market;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Advice;

internal static class MailCollectionAdvice
{
    internal static async Task<ActivityCandidate[]> Load(WorkspaceId workspaceId, AccountSnapshot snapshot, IReadModels models, bool isDemo)
    {
        if (isDemo) return [];

        var logs = await models.Current<CharacterOutgoingMail>(log => log.WorkspaceId == workspaceId);
        return SentMailRules.Compose(logs, snapshot.Characters, snapshot.Now)
            .GroupBy(mail => mail.RecipientId)
            .Select(ToCandidate)
            .ToArray();
    }

    static ActivityCandidate ToCandidate(IGrouping<CharacterId, AgendaSentMail> sends)
    {
        var latest = sends.First();
        var details = new MailCollectionDetails(sends.Sum(send => send.ItemCount), sends.Sum(send => (long)(send.MoneyCopper?.Value ?? 0)), latest.SentAt, latest.LastInboxObservedAt);
        var occurrence = Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(sends.Select(send => new { send.SenderId, send.RecordId }))));
        return new($"mail-collection:{sends.Key.Value}", ActivityKinds.MailCollection, "Agenda", AdviceNotes.AsWritten($"Collect mail on {latest.RecipientName?.Value}"), "MAIL_SENT_NOT_SEEN_COLLECTED",
            AdviceNotes.AsWritten(FormattableString.Invariant($"Items: {details.ItemCount}; attached money: {details.MoneyCopper} copper. Sent, not yet seen collected.")), occurrence, 5, AdvisorConfidence.Inferred)
        {
            CharacterId = sends.Key,
            CharacterName = latest.RecipientName?.Value ?? string.Empty,
            MailCollection = details,
            ProgressPoints = 1,
            GoldUnknownReason = AdviceNotes.AsWritten("Attached money is not liquid gold or new income."),
            RiskReason = AdviceNotes.AsWritten("Check the mailbox in game; a send does not prove delivery."),
            Evidence =
            [
                new("Outgoing mail log", FactTypes.Observed, "Latest recorded send to this character.", details.LatestSentAt, false),
                new("Recipient inbox", details.LastInboxObservedAt is null ? FactTypes.Inferred : FactTypes.Observed,
                    details.LastInboxObservedAt is null ? "No dated inbox observation." : "Last dated inbox observation.", details.LastInboxObservedAt, false)
            ],
            Assumptions = [WorkspaceAdvice.TimeAssumption],
            Link = "/agenda"
        };
    }
}
