using ForeverAtlas.Advisor.Mcp.Proposals;
using ForeverAtlas.Advisor.Mcp.Proposals.Proposing;
using ForeverAtlas.Workspaces;
using Microsoft.Extensions.Time.Testing;
using Workspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Specs.Advisor.Mcp.Proposals.for_deciding;

public class when_queuing_with_an_expired_or_mismatched_grant
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void should_not_queue_when_the_grant_expires_or_the_setting_is_from_another_workspace(bool expired)
    {
        var local = WorkspaceId.New();
        var foreign = WorkspaceId.New();
        var clock = new FakeTimeProvider();
        var now = clock.GetUtcNow();
        var command = new ProposeMcpWrite(ProposalId.New(), local, WriteToolArguments.Goal,
            WriteToolArguments.ForGoal(0, 71, 15), new(Guid.NewGuid()), expired ? now : now.AddMinutes(1));

        var result = command.Handle(new Workspace(local, "Local", false, now), new(expired ? local : foreign, true), null, clock);

        Assert.False(result.TryGetResult(out _));
    }
}
