using ForeverAtlas.Ledger.OwnTransfers;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import;

/// <summary>A collected transfer on its recipient's snapshot, with a source key rather than a sender name.</summary>
public record ExportedOwnMailTransfer(SourceCharacterKey SenderKey, OwnMailReceipt Receipt)
{
    internal static bool ValidCharacter(AccountExport export, ExportedCharacter? character)
    {
        if (character?.Sections?.OwnMailTransfers is not { } rows) return true;
        if (export.Source?.Id?.Value != "forever-atlas-addon" || !ValidSourceIdentity(export.AccountAlias?.Value)) return false;
        return ValidSourceIdentity(character.SourceCharacterKey?.Value) && rows.Length <= OwnMailReceipt.MaximumRecords &&
            rows.All(row => row is not null && row.ValidFor(character.SourceCharacterKey!, export.ExportedAt)) &&
            rows.DistinctBy(row => row.Receipt.RecordId, StringComparer.Ordinal).Count() == rows.Length;
    }

    bool ValidFor(SourceCharacterKey recipient, DateTimeOffset exportedAt) =>
        ValidSourceIdentity(SenderKey?.Value) && SenderKey != recipient &&
        Receipt is { } receipt && receipt.IsValid() && receipt.CompletedAt <= exportedAt;

    static bool ValidSourceIdentity(string? key) =>
        !string.IsNullOrWhiteSpace(key) && !key.Trim().Equals("Unknown", StringComparison.OrdinalIgnoreCase);

    internal static IEnumerable<EventForEventSourceId> Observations(
        WorkspaceId workspace, AccountExport export, ExportedCharacter[] characters, Func<CharacterId, CharacterId> route)
    {
        var accountKeys = characters.Select(character => character.SourceCharacterKey).ToHashSet();
        CharacterId Resolve(SourceCharacterKey key) => route(CharacterId.For(workspace, export.AccountAlias, key));
        foreach (var character in characters.Where(character => ValidCharacter(export, character)))
        {
            var recipient = Resolve(character.SourceCharacterKey);
            foreach (var transfer in character.Sections.OwnMailTransfers ?? [])
            {
                if (!accountKeys.Contains(transfer.SenderKey)) continue;
                var sender = Resolve(transfer.SenderKey);
                if (sender != recipient) yield return new OwnMailTransferCompleted(workspace, sender, recipient, transfer.Receipt).OnStream();
            }
        }
    }
}
