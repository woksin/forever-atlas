using ForeverAtlas.Advisor.Mcp.Proposals.Inbox;
using ForeverAtlas.Workspaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ForeverAtlas.Specs.Advisor.Mcp.Proposals.for_listing;

public class when_no_proposal_was_ever_recorded
{
    // The reducer's SQL sink creates the proposal table on its first write; before that the inbox is empty, not a failure.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_list_an_empty_inbox(bool decided)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new ForeverAtlasDbContext(new DbContextOptionsBuilder<ForeverAtlasDbContext>().UseSqlite(connection).Options);

        var rows = await ProposalInboxApi.Page(db, WorkspaceId.New(), decided, 0, 0, CancellationToken.None);

        Assert.Empty(rows);
    }
}
