// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.TooltipPrices;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Addon.TooltipPrices;

public class when_selecting_last_trades_for_export : Specification
{
    static readonly DateTimeOffset _now = DateTimeOffset.UnixEpoch.AddDays(100);
    readonly WorkspaceId _workspace = new(Guid.NewGuid());
    readonly WorkspaceId _otherWorkspace = new(Guid.NewGuid());
    readonly AccountAlias _account = new("owned-account");
    readonly CharacterId _owner = new(Guid.NewGuid());
    readonly CharacterId _alt = new(Guid.NewGuid());
    readonly CharacterId _otherAccount = new(Guid.NewGuid());
    readonly CharacterId _removed = new(Guid.NewGuid());
    readonly CharacterId _sample = new(Guid.NewGuid());
    LastTradeRow[] _rows = null!;

    void Because()
    {
        var characters = LastTradeRows.OwnCharacters(
            [Character(_owner, _account), Character(_alt, _account), Character(_otherAccount, new("other-account")),
             Character(_removed, _account), Character(_sample, _account) with { IsDemo = true }],
            _workspace, _account, [_owner.Value, _alt.Value, _otherAccount.Value, _sample.Value]);
        _rows = new LastTradeRows(_workspace, characters, _now).Select(
            [Invoice(_workspace, _owner, _now.AddDays(-3)), Invoice(_workspace, _owner, _now) with { IsPending = true },
             Invoice(_otherWorkspace, _owner, _now), Invoice(_workspace, _sample, _now),
             Invoice(_workspace, _owner, _now) with { IsSample = true },
             Invoice(_workspace, _owner, _now) with { Kind = AuctionMailKind.Expired }],
            new(_workspace, [Log(_alt, _now.AddDays(-1)), Log(_otherAccount, _now), Log(_removed, _now)]));
    }

    [Fact] void should_export_only_the_newest_own_trade_across_alts_without_names()
    {
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var expected = JsonSerializer.SerializeToElement(new[]
        {
            new { ItemId = 42, UnitCopper = 250L, Kind = "bought", RecordedAt = _now.AddDays(-1).ToUnixTimeSeconds() }
        }, json);
        JsonElement.DeepEquals(JsonSerializer.SerializeToElement(_rows, json), expected).ShouldBeTrue();
    }

    CharacterDetail Character(CharacterId id, AccountAlias account) =>
        new(id, _workspace, new("Character"), null, null, null, null, new("eu"), new("forever"), _now, false, [], AccountAlias: account);

    static AuctionMailOutcome Invoice(WorkspaceId workspace, CharacterId character, DateTimeOffset at) =>
        new(Guid.NewGuid(), workspace, character, AuctionMailKind.Sale, "Item", 4, 800, 50, 40, 810, false, at) { ItemId = new(42) };

    static JournalatorCharacterLog Log(CharacterId character, DateTimeOffset at) => new("source-key", character, "journalator",
        [new(Guid.NewGuid(), JournalatorRowKind.AuctionPurchase, at, "Item", 42, 2, GrossCopper: 500)]);
}
