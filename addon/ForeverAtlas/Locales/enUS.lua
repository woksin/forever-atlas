local _, ns = ...
-- Labels for navigation, collection and tooltip preferences; enUS is the fallback locale.
ns.L = {
    title = "Forever Atlas", today = "Today", characters = "Characters", inventory = "Inventory search",
    professions = "Professions", timers = "Timers", session = "Farm session", guide = "Guide / Shopping", settings = "Settings",
    unknown = "Unknown", noCharacter = "No current character observation", noAdvice = "Companion advice unavailable",
}
ns.collectionOrder = {
    { "identity", "Character identity (required for collection)" },
    { "bags", "Bags" }, { "bank", "Personal bank" }, { "mail", "Mailbox attachments and auction invoices" }, { "equipment", "Equipment" },
    { "money", "Gold balance" }, { "currencies", "Currencies" }, { "professions", "Professions, recipes and cooldowns" },
    { "stats", "Character stats" }, { "talents", "Talent ranks or active loadout ID" }, { "quests", "Quest log and completed quest IDs" },
    { "reputation", "Reputation" }, { "lockouts", "Instance lockouts" }, { "auctions", "Own auction listings" },
    { "mounts", "Collected mount journal IDs" }, { "clientBuild", "Client build and realm" }, { "sessions", "Manual farm sessions" },
}
ns.tooltipOrder = {
    { "stock", "Observed own items by character and location" }, { "vendor", "Cached vendor value" },
    { "market", "Cached market net estimate" }, { "de", "Cached disenchant estimate" }, { "crafters", "Observed crafters" },
    { "transfer", "Cached transfer and reservation" }, { "upgrade", "Cached upgrade hint" },
}
