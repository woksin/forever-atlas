using ForeverAtlas.Advisor.Mcp.Proposals.Inbox;
using ForeverAtlas.Specs.Infrastructure;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Advisor.Mcp.Proposals.for_listing;

public class when_no_proposal_was_ever_recorded
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_list_an_empty_inbox(bool decided)
    {
        var rows = await ProposalInboxApi.Page(new InMemoryReadModels(), WorkspaceId.New(), decided, 0, 0, CancellationToken.None);

        Assert.Empty(rows);
    }
}
