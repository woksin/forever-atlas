using ForeverAtlas.Advisor.Mcp.Loopback;
using ForeverAtlas.Advisor.Tools.Catalog;
using ForeverAtlas.Diagnostics.Logging;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_storage_advice_with_an_invalid_page : given.two_workspaces
{
    readonly ILogger _logger = Substitute.For<ILogger>();
    readonly ILoggerFactory _loggerFactory = Substitute.For<ILoggerFactory>();
    Exception? _refusal;
    ReviewedDiagnostic _audit = null!;

    void Establish() => _loggerFactory.CreateLogger(Arg.Any<string>()).Returns(_logger);

    async Task Because()
    {
        var auditLogger = new Logger<LocalMcpTools>(_loggerFactory);
        _refusal = await Catch.Exception(() => ThroughBoundary(tools => tools.Storage(default, page: -1), auditLogger: auditLogger));
        _audit = _logger.ReceivedCalls().Where(call => call.GetMethodInfo().Name == nameof(ILogger.Log))
            .Select(call => Assert.IsType<ReviewedDiagnostic>(call.GetArguments()[2])).Single();
    }

    [Fact]
    public void should_reject_the_page() => _refusal.ShouldBeOfExactType<McpException>();

    [Fact]
    public void should_audit_the_rejected_storage_read()
    {
        Assert.Contains(ToolCatalog.Storage, _audit.Message, StringComparison.Ordinal);
        Assert.Contains("Invalid", _audit.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void should_not_hash_the_rejected_page() => _audit.AuditDigest.ShouldBeNull();
}
