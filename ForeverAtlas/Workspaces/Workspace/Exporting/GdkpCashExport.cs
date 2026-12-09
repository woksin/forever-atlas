using System.Text.Json.Serialization;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Gdkp;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>The active version of one player-entered GDKP movement; no other player's bids or transactions.</summary>
public record GdkpCashExport(Guid Id, Guid? CharacterId, string Raid, string RaidDate,
    [property: JsonRequired] CashDirection Direction, long Copper)
{
    internal static GdkpCashExport From(LedgerEntry entry) =>
        new(entry.Id.Value, entry.CharacterId?.Value, entry.Description!, GdkpRaidDate.FromLedgerDate(entry.HappenedAt), entry.Direction, entry.Amount.Value);
}
