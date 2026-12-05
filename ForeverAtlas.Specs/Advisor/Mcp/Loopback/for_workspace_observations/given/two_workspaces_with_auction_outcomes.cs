using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations.given;

public abstract class two_workspaces_with_auction_outcomes : two_workspaces
{
    protected const int OwnItem = 81501;
    const int ForeignItem = 81502;

    void Establish()
    {
        Rows(new WorkspaceContents(_foreign, false, [_foreignCharacter.Value], []),
            new WorkspaceContents(_granted, false, [_ownCharacter.Value], []));
        Rows(Book(_foreign, _foreignCharacter, ForeignItem), Book(_granted, _ownCharacter, OwnItem));
    }

    static JournalatorLogBook Book(WorkspaceId workspace, CharacterId character, int itemId) =>
        new(workspace, [new("Character", character, "Journalator", [new(Guid.NewGuid(), JournalatorRowKind.AuctionSale, _observedAt, null, itemId, 1)])]);
}
