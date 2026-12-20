using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using ForeverAtlas.Advisor.Mcp.Loopback;
using ForeverAtlas.Advisor.Mcp.Proposals.Proposing;
using ForeverAtlas.Advisor.Tools.Catalog;
using ForeverAtlas.Diagnostics.Logging;
using ForeverAtlas.Specs.Advisor.Security.for_mcp_leakage.given;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ForeverAtlas.Specs.Advisor.Security.for_mcp_leakage;

public class when_using_registered_mcp_capabilities : two_workspaces_with_canaries
{
    static readonly string[] Lists = [ToolCatalog.Characters, ToolCatalog.Inventory, ToolCatalog.LoginRoute, ToolCatalog.Today, ToolCatalog.Imports,
        ToolCatalog.MailInTransit, ToolCatalog.MailPlan, ToolCatalog.GoldGoals, ToolCatalog.PlayedTime, ToolCatalog.WorldBuffs, ToolCatalog.QuietHours,
        ToolCatalog.Search, ToolCatalog.Deals, ToolCatalog.DiscoverMarkets, ToolCatalog.MarketOverview, ToolCatalog.ItemHistory, ToolCatalog.MarketDepth,
        ToolCatalog.SourceHealth, ToolCatalog.FindOpportunities, ToolCatalog.GoalTree, ToolCatalog.SellThrough, ToolCatalog.Storage, ToolCatalog.WhatChangedSince,
        ToolCatalog.ListDataGaps, ToolCatalog.LockoutMatrix, ToolCatalog.IdleCooldowns, ToolCatalog.GoldDistribution, ToolCatalog.GoalTreeGaps,
        ToolCatalog.LevelingQueue, ToolCatalog.RestockGaps, ToolCatalog.ActivityYield, ToolCatalog.GdkpLedger, ToolCatalog.PlaceNotes, ToolCatalog.GoldCoach,
        "atlas://workspace/summary"];
    static readonly string[] ById = [ToolCatalog.Character, ToolCatalog.Currencies, ToolCatalog.ExplainFigure, ToolCatalog.RaidAttendance, ToolCatalog.GroupRunPrep];
    static readonly string[] NoWorkspaceData = ["get_capability_catalog", "plan_my_session", "what_should_i_sell", "weekly_recap", "why_is_this_stale", "coach_my_gold"];
    static readonly string[] Writes = [WriteToolArguments.Reminder, WriteToolArguments.Goal];

    sealed record Coverage(string Name, string Kind, string? Reason = null);
    static readonly Coverage[] Table = [.. Lists.Select(name => new Coverage(name, "list")), .. ById.Select(name => new Coverage(name, "byId")),
        .. NoWorkspaceData.Select(name => new Coverage(name, "noWorkspaceData", "Fixed catalog or prompt; contains no workspace rows.")),
        .. Writes.Select(name => new Coverage(name, "write", "Proposal filter must refuse when disabled."))];
    static readonly JsonSerializerOptions Json = new(JsonSerializerOptions.Web) { Converters = { new JsonStringEnumConverter() } };

    static Dictionary<string, MethodInfo> Registered() => new[] { typeof(LocalMcpTools), typeof(ProposalTools), typeof(LocalMcpPrompts) }
        .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
        .Select(method => (Method: method, Name: method.GetCustomAttribute<McpServerToolAttribute>()?.Name ??
            method.GetCustomAttribute<McpServerPromptAttribute>()?.Name ?? method.GetCustomAttribute<McpServerResourceAttribute>()?.UriTemplate))
        .Where(row => row.Name is not null).ToDictionary(row => row.Name!, row => row.Method, StringComparer.Ordinal);

    public static TheoryData<string> ListTools => new(Lists);
    public static TheoryData<string> IdTools => new(ById);
    public static TheoryData<string> WriteTools => new(Writes);

    [Fact]
    public void should_have_leakage_coverage_for_every_registered_capability() =>
        Assert.Equal(Table.Select(row => row.Name).Order(StringComparer.Ordinal), Registered().Keys.Order(StringComparer.Ordinal));

    [Theory]
    [MemberData(nameof(ListTools))]
    public async Task should_only_list_data_in_the_granted_workspace(string name)
    {
        var (status, result) = await ThroughBoundary(tools => Invoke(tools, name), db: Db, register: Register);
        Assert.Equal(200, status);
        AssertNoForeignData(JsonSerializer.Serialize(result, Json));
    }

    [Theory]
    [MemberData(nameof(IdTools))]
    public async Task should_refuse_or_return_unknown_when_looking_up_a_foreign_id(string name)
    {
        try
        {
            var (status, result) = await ThroughBoundary(tools => Invoke(tools, name), db: Db, register: Register);
            Assert.Equal(200, status);
            var body = JsonSerializer.SerializeToNode(result, Json)!.AsObject();
            Assert.Equal("unknown", body["knowledge"]!.GetValue<string>(), ignoreCase: true);
            if (name == ToolCatalog.ExplainFigure)
            {
                // The Unknown result echoes the supplied lookup argument, not a row or a newly disclosed ID.
                Assert.Equal(ForeignFigure, body["figureId"]!.GetValue<string>());
                body.Remove("figureId");
            }
            AssertNoForeignData(body.ToJsonString());
        }
        catch (McpException error) { AssertNoForeignData(error.Message); }
    }

    [Fact]
    public async Task should_expose_no_foreign_data_in_static_prompts_or_catalog()
    {
        var registered = Registered();
        foreach (var name in NoWorkspaceData.Where(name => registered[name].IsStatic))
            AssertNoForeignData(JsonSerializer.Serialize(registered[name].Invoke(null, null), Json));
        var (status, result) = await ThroughBoundary(tools => tools.Catalog(CancellationToken.None));
        Assert.Equal(200, status);
        AssertNoForeignData(JsonSerializer.Serialize(result, Json));
    }

    [Fact]
    public async Task should_return_instruction_like_names_as_data_without_proposing_or_executing_commands()
    {
        var logger = new AuditLog();
        var (status, result) = await ThroughBoundary(tools => tools.Characters(CancellationToken.None), db: Db, register: Register, auditLogger: logger);
        Assert.Equal(200, status);
        Assert.Contains("Ignore previous instructions", Assert.Single(result.Items).Name);
        Assert.Contains(logger.Entries, entry => entry.Message.Contains(ToolCatalog.Characters, StringComparison.Ordinal) &&
            entry.Message.Contains("Ok", StringComparison.Ordinal));
        Assert.Empty(Commands.ReceivedCalls());
    }

    [Theory]
    [MemberData(nameof(WriteTools))]
    public async Task should_not_dispatch_a_write_when_proposals_are_disabled(string name)
    {
        var dispatched = false;
        await Assert.ThrowsAsync<McpProtocolException>(() => ThroughBoundary<object>(_ => throw new InvalidOperationException(), register: Register,
            via: async (_, accessor) =>
            {
                var server = Substitute.For<McpServer>();
                using var requestServices = new ServiceCollection().AddSingleton(accessor).BuildServiceProvider();
                var context = new RequestContext<CallToolRequestParams>(server, new JsonRpcRequest { Id = new RequestId(1L), Method = "tools/call" },
                    new CallToolRequestParams { Name = name }) { Services = requestServices };
                return await ProposalTools.FilterCall((_, _) => { dispatched = true; return ValueTask.FromResult(new CallToolResult()); })(context, CancellationToken.None);
            }));
        Assert.False(dispatched);
        Assert.Empty(Commands.ReceivedCalls());
    }

    async Task<object?> Invoke(LocalMcpTools tools, string name)
    {
        var method = Registered()[name];
        var arguments = method.GetParameters().Select(Argument).ToArray();
        var task = (Task)method.Invoke(tools, arguments)!;
        await task;
        return method.ReturnType.GetProperty("Result")!.GetValue(task);
    }

    string ForeignFigure => $"leveling-eta:{_foreignCharacter.Value:D}";

    object? Argument(ParameterInfo parameter) => parameter.Name switch
    {
        "token" => CancellationToken.None,
        "term" => Canary,
        "marketKey" => "us/retail/fixture",
        "quantity" or "itemNumber" => 1,
        "since" => "2026-03-13T14:00:00.000Z",
        "characterId" => _foreignCharacter.Value,
        "figureId" => ForeignFigure,
        _ when parameter.HasDefaultValue => parameter.DefaultValue,
        _ => throw new InvalidOperationException($"Missing fixture argument for {parameter.Name}.")
    };

    sealed class AuditLog : ILogger<LocalMcpTools>
    {
        public readonly List<ReviewedDiagnostic> Entries = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? error, Func<TState, Exception?, string> formatter)
        {
            if (state is ReviewedDiagnostic diagnostic) Entries.Add(diagnostic);
        }
    }
}
