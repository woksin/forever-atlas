namespace ForeverAtlas.Advisor.Tools.Catalog;

internal static class ToolCatalog
{
    public const string Version = "1.0.0";
    public const string Characters = "list_characters";
    public const string Character = "get_character";
    public const string Inventory = "get_inventory_summary";
    public const string Today = "get_today_summary";
    public const string Imports = "get_import_history";

    public static CatalogEntry[] Entries =>
    [
        new("get_capability_catalog", "Advisor", "available"),
        new(Characters, "Characters", "available"), new(Character, "Characters", "available"),
        new(Inventory, "Characters", "available"), new(Today, "Today", "available"), new(Imports, "Accounts", "available"),
        .. Planned("Workspaces", "get_workspace_summary"),
        .. Planned("Inventory", "search_inventory"),
        .. Planned("Progression", "get_gear_upgrades", "get_quest_and_unlock_plan"),
        .. Planned("Professions", "get_profession_plan", "get_profitable_recipes"),
        .. Planned("Agenda", "get_ready_cooldowns", "get_agenda"),
        .. Planned("Market", "discover_markets", "get_market_overview", "get_item_history", "get_market_depth", "get_source_health"),
        .. Planned("Workshop", "compare_item_dispositions"),
        .. Planned("Farming", "rank_farming_activities"),
        .. Planned("Content", "get_content_timeline", "analyze_content_impact"),
        .. Planned("Forecasting", "forecast_price", "backtest_strategy", "simulate_investment"),
        .. Planned("Today", "plan_play_session", "get_recommendation_evidence")
    ];

    static IEnumerable<CatalogEntry> Planned(string module, params string[] names) => names.Select(name => new CatalogEntry(name, module, "planned"));
}

public sealed record CatalogEntry(string Name, string SourceModule, string Availability, bool ReadOnly = true);
