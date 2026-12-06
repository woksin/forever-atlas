using System.Text.Json;
using ForeverAtlas.Advisor;
using ForeverAtlas.Advisor.Mcp.Loopback;
using ForeverAtlas.Specs.Advisor.Security.for_mcp_leakage.given;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace ForeverAtlas.Specs.Advisor.Security.for_mcp_leakage;

public class when_releasing_mcp_results : two_workspaces_with_canaries
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task should_only_disclose_a_released_result_to_its_workspace(bool expire, bool oversized)
    {
        var clock = new FakeTimeProvider(_observedAt.AddHours(3));
        using var disclosure = new McpDisclosure(clock);
        var directory = Path.Combine(Path.GetTempPath(), $"atlas-mcp-disclosure-spec-{Guid.NewGuid():N}");
        var budget = new AdvisorBudget(clock, Path.Combine(directory, "budget.sqlite"));
        const string released = "local workspace observation";
        try
        {
            var call = ThroughBoundary<CallToolResult>(_ => throw new InvalidOperationException(), register: services =>
            {
                services.AddSingleton<TimeProvider>(clock).AddSingleton(disclosure).AddSingleton(budget);
            }, via: async (_, accessor) =>
            {
                using var services = new ServiceCollection().AddSingleton(accessor).BuildServiceProvider();
                var context = new RequestContext<CallToolRequestParams>(Substitute.For<McpServer>(),
                    new JsonRpcRequest { Id = new RequestId(1L), Method = "tools/call" },
                    new CallToolRequestParams { Name = "list_characters" }) { Services = services };
                return await McpReleaseBoundary.Tool((_, _) =>
                {
                    if (expire) clock.Advance(TimeSpan.FromHours(1));
                    return ValueTask.FromResult(new CallToolResult
                    {
                        Content = [new TextContentBlock { Text = oversized ? new('x', 512 * 1024) : released }]
                    });
                })(context, CancellationToken.None);
            });

            if (expire || oversized)
            {
                await Assert.ThrowsAsync<McpException>(() => call);
                Assert.Empty(disclosure.ForWorkspace(_granted));
            }
            else
            {
                var (status, result) = await call;
                Assert.Equal(200, status);
                var entry = Assert.Single(disclosure.ForWorkspace(_granted));
                Assert.Equal(JsonSerializer.Serialize(result, McpJsonUtilities.ProtocolOptions), entry.Result);
            }
            Assert.Empty(disclosure.ForWorkspace(_foreign));
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }
}
