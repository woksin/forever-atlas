namespace ForeverAtlas.Advisor.Tools.Catalog;

internal static class ToolCatalog
{
    public const string Version = "1.18.0";
    public const string Characters = "list_characters";
    public const string Character = "get_character";
    public const string Inventory = "get_inventory_summary";
    public const string LoginRoute = "get_login_route";
    public const string Today = "get_today_summary";
    public const string Imports = "get_import_history";
    public const string Currencies = "get_character_currencies";
    public const string MailInTransit = "get_mail_in_transit";
    public const string MailPlan = "get_mail_routing_plan";
    public const string GoldGoals = "get_gold_goals";
    public const string PlayedTime = "get_played_time";
    public const string WorldBuffs = "get_world_buffs";
    public const string QuietHours = "get_notification_quiet_hours";
    public const string Search = "search_workspace";
    public const string Deals = "find_deals";
    public const string DiscoverMarkets = "discover_markets";
    public const string MarketOverview = "get_market_overview";
    public const string ItemHistory = "get_item_history";
    public const string MarketDepth = "get_market_depth";
    public const string SourceHealth = "get_source_health";
    public const string FindOpportunities = "find_opportunities";
    public const string GoalTree = "get_account_goal_tree";
    public const string SellThrough = "get_sell_through_outcomes";
    public const string Storage = "get_storage_advice";
    public const string GoldCoach = "get_gold_coach";
    public const string ExplainFigure = "explain_figure";
    public const string WhatChangedSince = "what_changed_since";
    public const string ListDataGaps = "list_data_gaps";

    public const string LockoutMatrix = "get_lockout_matrix";
    public const string RaidAttendance = "get_raid_attendance";
    public const string GroupRunPrep = "get_group_run_prep";

    public const string IdleCooldowns = "get_idle_cooldowns";
    public const string GoldDistribution = "get_alt_gold_distribution";
    public const string GoalTreeGaps = "get_goal_tree_gaps";
    public const string LevelingQueue = "get_alt_leveling_queue";
    public const string RestockGaps = "get_restock_gaps";
    public const string ActivityYield = "get_activity_yield";
    public const string GdkpLedger = "get_gdkp_ledger";
    public const string PlaceNotes = "list_place_notes";

    // Explicit assistant/MCP allowlist: do not register players-met, even for an opted-in workspace.
    public static CatalogEntry[] Entries =>
    [
        new("get_capability_catalog", "Advisor", "available"),
        new(Characters, "Characters", "available"), new(Character, "Characters", "available"),
        new(Inventory, "Characters", "available"), new(Today, "Today", "available"), new(Imports, "Accounts", "available"),
        new(LoginRoute, "Today", "available"),
        new(Currencies, "Characters", "available"), new(MailInTransit, "Inventory", "available"), new(MailPlan, "Inventory", "available"),
        new(GoldGoals, "Goals", "available"), new(PlayedTime, "Progression", "available"), new(WorldBuffs, "Agenda", "available"),
        new(QuietHours, "Notifications", "available"), new(Search, "Workspaces", "available"),
        new(Deals, "Market", "available"), new(GoalTree, "Goals", "available"), new(SellThrough, "Market", "available"),
        new(Storage, "Inventory", "available"), new(ExplainFigure, "Advisor", "available"),
        new(WhatChangedSince, "Today", "available"), new(ListDataGaps, "Settings", "available"),
        new(LockoutMatrix, "Agenda", "available"), new(RaidAttendance, "Agenda", "available"), new(IdleCooldowns, "Professions", "available"),
        new(GoldDistribution, "Goals", "available"), new(GoalTreeGaps, "Goals", "available"),
        new(LevelingQueue, "Progression", "available"), new(RestockGaps, "Inventory", "available"), new(ActivityYield, "Today", "available"),
        new(GdkpLedger, "Ledger", "available"), new(GoldCoach, "Economy", "available"),
        new(GroupRunPrep, "Progression", "available"),

        .. Planned("Workspaces", "get_workspace_summary"),
        .. Planned("Inventory", "search_inventory"),
        .. Planned("Progression", "get_gear_upgrades", "get_quest_and_unlock_plan"),
        .. Planned("Professions", "get_profession_plan", "get_profitable_recipes"),
        .. Planned("Agenda", "get_ready_cooldowns", "get_agenda"),
        new(DiscoverMarkets, "Market", "available"), new(MarketOverview, "Market", "available"),
        new(ItemHistory, "Market", "available"), new(MarketDepth, "Market", "available"),
        new(SourceHealth, "Market", "available"), new(FindOpportunities, "Market", "available"),
        .. Planned("Market", "get_opportunity_plan"),
        .. Planned("Workshop", "compare_item_dispositions"),
        new(PlaceNotes, "Farming", "available"),
        .. Planned("Farming", "rank_farming_activities"),
        .. Planned("Content", "get_content_timeline", "analyze_content_impact"),
        .. Planned("Forecasting", "forecast_price", "backtest_strategy", "simulate_investment"),
        .. Planned("Today", "plan_play_session", "get_recommendation_evidence")
    ];

    static IEnumerable<CatalogEntry> Planned(string module, params string[] names) => names.Select(name => new CatalogEntry(name, module, "planned"));
}

public sealed record CatalogEntry(string Name, string SourceModule, string Availability, bool ReadOnly = true);
