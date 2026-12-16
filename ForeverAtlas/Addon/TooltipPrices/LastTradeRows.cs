// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Addon.TooltipPrices;

internal sealed record LastTradeRow(int ItemId, long UnitCopper, string Kind, long RecordedAt);

internal sealed class LastTradeRows(WorkspaceId workspace, IReadOnlySet<CharacterId> characters, DateTimeOffset now)
{
    const long MaximumExactInteger = 9007199254740991;

    internal static HashSet<CharacterId> OwnCharacters(IEnumerable<CharacterDetail> characters, WorkspaceId workspace,
        AccountAlias account, Guid[] roster)
    {
        var rosterIds = roster.ToHashSet();
        return characters.Where(alt => alt.WorkspaceId == workspace && !alt.IsDemo && alt.AccountAlias == account && rosterIds.Contains(alt.Id.Value))
            .Select(alt => alt.Id).ToHashSet();
    }

    internal async Task<LastTradeRow[]> Load(IReadModels models, CancellationToken cancellationToken)
    {
        if (characters.Count == 0) return [];
        var roster = characters.ToArray();
        var invoices = await models.Current<AuctionMailOutcome>(row => row.WorkspaceId == workspace && !row.IsSample &&
            !row.IsPending && roster.Contains(row.CharacterId)).WaitAsync(cancellationToken);
        var journal = await models.GetInstanceById<JournalatorLogBook>(workspace.Value).WaitAsync(cancellationToken);
        return Select(invoices, journal);
    }

    internal LastTradeRow[] Select(IEnumerable<AuctionMailOutcome> invoices, JournalatorLogBook? journal) =>
        [.. invoices.Where(row => row.WorkspaceId == workspace && characters.Contains(row.CharacterId) && !row.IsSample && !row.IsPending)
            .Select(row => Create(row.ItemId?.Value, row.GrossCopper, row.Quantity, row.ObservedAt, row.Kind switch
            {
                AuctionMailKind.Sale => "sold",
                AuctionMailKind.Purchase => "bought",
                _ => null
            }))
            .Concat(LoggedTrades(journal)).OfType<Trade>()
            .OrderByDescending(trade => trade.At).ThenBy(trade => trade.Row.ItemId).ThenBy(trade => trade.Row.Kind, StringComparer.Ordinal)
            .ThenBy(trade => trade.Row.UnitCopper).DistinctBy(trade => trade.Row.ItemId).Take(TooltipPriceRows.MaximumItems).Select(trade => trade.Row)];

    IEnumerable<Trade?> LoggedTrades(JournalatorLogBook? journal) => journal?.Id == workspace
        ? journal.Logs.Where(log => characters.Contains(log.CharacterId)).SelectMany(log => log.Rows)
            .Select(row => Create(row.ItemId, row.GrossCopper, row.Quantity, row.At, row.Kind switch
            {
                JournalatorRowKind.AuctionSale => "sold",
                JournalatorRowKind.AuctionPurchase => "bought",
                _ => null
            }))
        : [];

    Trade? Create(int? itemId, long? grossCopper, int? quantity, DateTimeOffset at, string? kind)
    {
        var recordedAt = at.ToUnixTimeSeconds();
        if (kind is null || recordedAt <= 0 || at > now) return null;
        if (itemId is not > 0 || grossCopper is not > 0 || quantity is not > 0) return null;
        var unitCopper = Math.Round((decimal)grossCopper.Value / quantity.Value, MidpointRounding.AwayFromZero);
        return unitCopper is > 0 and <= MaximumExactInteger ? new(new(itemId.Value, (long)unitCopper, kind, recordedAt), at) : null;
    }

    sealed record Trade(LastTradeRow Row, DateTimeOffset At);
}
