using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Market.Prices.Current.for_ScreenerPricesInWorkspace.given;

public class own_auction_outcomes : Specification
{
    protected readonly DateTimeOffset _now = DateTimeOffset.UnixEpoch.AddDays(40);
    protected readonly WorkspaceId _workspace = new(Guid.NewGuid());
    protected readonly CharacterId _character = new(Guid.NewGuid());
    protected readonly CharacterId _outsideCharacter = new(Guid.NewGuid());
    internal AuctionOutcomeHistory.OutcomeEvidence _evidence = null!;

    void Establish()
    {
        var at = _now.AddDays(-1);
        var roster = new WorkspaceContents(_workspace, false, [_character.Value], []);
        var book = new JournalatorLogBook(_workspace,
        [
            new("own", _character, "Journalator",
            [
                .. Outcomes(1, 3, 2, at),
                .. Outcomes(2, 3, 7, at),
                .. Outcomes(3, 1, 0, at),
                .. Outcomes(4, 0, 5, at),
                .. Outcomes(5, 5, 0, _now.AddDays(-31))
            ]),
            new("outside", _outsideCharacter, "Journalator", [.. Outcomes(6, 5, 0, at)])
        ]);
        _evidence = new(roster, book, [], []);
    }

    static IEnumerable<JournalatorLogRow> Outcomes(int itemId, int sold, int expired, DateTimeOffset at) =>
        Enumerable.Range(0, sold + expired).Select(index => new JournalatorLogRow(Guid.NewGuid(),
            index < sold ? JournalatorRowKind.AuctionSale : JournalatorRowKind.AuctionExpired, at, null, itemId, 1));
}
