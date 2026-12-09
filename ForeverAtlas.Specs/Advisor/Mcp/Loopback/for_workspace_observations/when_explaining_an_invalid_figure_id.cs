using ForeverAtlas.Advisor.Mcp.Loopback;
using ForeverAtlas.Advisor.Tools.Catalog;
using ForeverAtlas.Diagnostics.Logging;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_explaining_an_invalid_figure_id : given.two_workspaces
{
    [Theory]
    [InlineData("")]
    [InlineData("unrecognized:1")]
    [InlineData("leveling-eta:00000000-0000-0000-0000-000000000000")]
    [InlineData("storage-advice:consolidation:01")]
    [InlineData("market-price-quote:1\n")]
    [InlineData("market-price-quote:1:other-workspace")]
    [InlineData("scorecard:loot:2026-03-14:UTC")]
    [InlineData("scorecard:advice:2026-03-09:Etc/MadeUp")]
    public async Task should_reject_without_hashing(string figureId)
    {
        var logger = Substitute.For<ILogger>();
        var factory = Substitute.For<ILoggerFactory>();
        factory.CreateLogger(Arg.Any<string>()).Returns(logger);
        var auditLogger = new Logger<LocalMcpTools>(factory);

        var refusal = await Catch.Exception(() => ThroughBoundary(tools => tools.ExplainFigure(figureId, default), auditLogger: auditLogger));
        refusal.ShouldBeOfExactType<McpException>();
        var audit = logger.ReceivedCalls().Where(call => call.GetMethodInfo().Name == nameof(ILogger.Log))
            .Select(call => Assert.IsType<ReviewedDiagnostic>(call.GetArguments()[2])).Single();
        Assert.Contains(ToolCatalog.ExplainFigure, audit.Message, StringComparison.Ordinal);
        Assert.Contains("Invalid", audit.Message, StringComparison.Ordinal);
        audit.AuditDigest.ShouldBeNull();
    }
}
