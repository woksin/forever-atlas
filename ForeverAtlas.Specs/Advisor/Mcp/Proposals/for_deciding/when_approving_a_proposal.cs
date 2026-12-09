using Cratis.Arc.Commands;
using ForeverAtlas.Advisor.Mcp.Proposals;
using ForeverAtlas.Advisor.Mcp.Proposals.Deciding;
using ForeverAtlas.Advisor.Mcp.Proposals.Proposing;
using ForeverAtlas.Advisor.Mcp.Proposals.Setting;
using ForeverAtlas.Workspaces;
using Microsoft.Extensions.Time.Testing;
using Workspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Specs.Advisor.Mcp.Proposals.for_deciding;

public class when_approving_a_proposal
{
    [Theory]
    [InlineData("foreign workspace")]
    [InlineData("foreign revision")]
    [InlineData("changed arguments")]
    [InlineData("missing revision")]
    [InlineData("already decided")]
    [InlineData("expired")]
    public async Task should_not_dispatch_an_action_without_a_current_approval(string scenario)
    {
        var clock = new FakeTimeProvider();
        var local = WorkspaceId.New();
        var foreign = WorkspaceId.New();
        var now = clock.GetUtcNow();
        var localProposal = new McpWriteProposal(ProposalId.New(), local, WriteToolArguments.Goal,
            WriteToolArguments.ForGoal(0, 71, 15), new(Guid.NewGuid()), now.ToUnixTimeMilliseconds(), now.AddHours(24).ToUnixTimeMilliseconds());
        var foreignProposal = localProposal with { Id = ProposalId.New(), WorkspaceId = foreign };
        var workspace = scenario == "foreign workspace" ? foreign : local;
        var revision = scenario switch
        {
            "foreign revision" => foreignProposal.Revision(),
            "missing revision" => string.Empty,
            _ => localProposal.Revision()
        };
        var projected = scenario switch
        {
            "changed arguments" => localProposal with { Arguments = WriteToolArguments.ForGoal(0, 72, 15) },
            "already decided" => localProposal with { DecidedAt = now.ToUnixTimeMilliseconds(), Approved = true },
            _ => localProposal
        };
        if (scenario == "expired") clock.Advance(TimeSpan.FromHours(24));
        var pipeline = Substitute.For<ICommandPipeline>();
        var decision = new DecideMcpWrite(localProposal.Id, workspace, true, revision);

        var result = await decision.Handle(projected, new Workspace(workspace, "Workspace", false, now),
            new(workspace, true), pipeline, clock, CancellationToken.None);

        Assert.False(result.TryGetResult(out _));
        Assert.Empty(pipeline.ReceivedCalls());
    }
}
