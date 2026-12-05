using System.Reflection;
using ForeverAtlas.Advisor.Mcp.Loopback;
using ForeverAtlas.Advisor.Tools.Catalog;
using ModelContextProtocol.Server;

namespace ForeverAtlas.Specs.Advisor.Tools.Catalog.for_screen_coverage;

public class when_reviewing_screens_added_since_mcp_shipped : Specification
{
    static readonly Screen[] _screens =
    [
        new("Login route", "get_login_route", "Route reasons, source availability and time-budget ranking are composed across live React queries; share a server planner before exposing a twin."),
        new("Lockout matrix", "get_lockout_matrix"),
        new("Group run prep", "get_group_run_prep", "The card joins run-selected data across React queries and uses browser-local equipment thresholds; share run selection and define an explicit threshold policy first."),
        new("Idle cooldowns", "get_idle_cooldowns"),
        new("Alt gold distribution", "get_alt_gold_distribution"),
        new("Goal tree gaps", "get_goal_tree_gaps"),
        new("Alt leveling queue", "get_alt_leveling_queue"),
        new("Restock gaps", "get_restock_gaps"),
        new("Activity yield", "get_activity_yield")
    ];

    (bool CataloguedAsReadOnly, bool RegisteredAsReadOnly, bool TakesWorkspace)[] _coverage = [];

    void Because()
    {
        var catalog = ToolCatalog.Entries.ToLookup(entry => entry.Name);
        var tools = typeof(LocalMcpTools).GetMethods()
            .Select(method => (Method: method, Tool: method.GetCustomAttribute<McpServerToolAttribute>()))
            .Where(entry => entry.Tool is not null)
            .ToLookup(entry => entry.Tool!.Name);
        _coverage = [.. _screens.Select(screen => (
            catalog[screen.Tool].SingleOrDefault() is { Availability: "available", ReadOnly: true },
            tools[screen.Tool].SingleOrDefault().Tool is { ReadOnly: true, Destructive: false, OpenWorld: false },
            tools[screen.Tool].Any(tool => tool.Method.GetParameters().Any(parameter =>
                parameter.Name?.Contains("workspace", StringComparison.OrdinalIgnoreCase) == true))))];
    }

    [Fact]
    public void should_have_an_available_read_only_twin_or_a_recorded_deferral_for_each_screen() =>
        _screens.Where((screen, index) => _coverage[index] != (screen.Deferral is null, screen.Deferral is null, false) ||
            (screen.Deferral is not null && string.IsNullOrWhiteSpace(screen.Deferral)))
            .Select(screen => screen.Name).ShouldBeEmpty();

    sealed record Screen(string Name, string Tool, string? Deferral = null);
}
