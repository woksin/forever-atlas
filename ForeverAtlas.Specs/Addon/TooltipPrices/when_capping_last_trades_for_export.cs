// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.TooltipPrices;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Addon.TooltipPrices;

public class when_capping_last_trades_for_export : Specification
{
    readonly WorkspaceId _workspace = new(Guid.NewGuid());
    readonly CharacterId _owner = new(Guid.NewGuid());
    readonly DateTimeOffset _now = DateTimeOffset.UnixEpoch.AddDays(100);
    LastTradeRow[] _rows = null!;

    void Because() => _rows = new LastTradeRows(_workspace, new HashSet<CharacterId> { _owner }, _now).Select(
        [.. Enumerable.Range(1, 1002).Select(id => Invoice(id, _now.AddSeconds(-id))), Invoice(1, _now)], null);

    [Fact] void should_keep_the_newest_thousand_distinct_items() =>
        _rows.Select(row => row.ItemId).ShouldContainOnly(Enumerable.Range(1, 1000));

    AuctionMailOutcome Invoice(int itemId, DateTimeOffset at) =>
        new(Guid.NewGuid(), _workspace, _owner, AuctionMailKind.Sale, "Item", 1, 200, 0, 0, 200, false, at) { ItemId = new(itemId) };
}
