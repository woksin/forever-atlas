local _, ns = ...
-- Labels for navigation, collection and tooltip preferences; enUS is the fallback locale.
ns.L = {
    title = "Forever Atlas", today = "Today", agenda = "Agenda", characters = "Characters", inventory = "Inventory search",
    professions = "Professions", timers = "Timers", session = "Farm session", guide = "Guide / Shopping", settings = "Settings",
    agendaUnavailable = "Cached agenda unavailable",
    agendaCachedAt = "Cached agenda · generated %s",
    agendaCacheNotice = "Times use your client's local clock. Status and source are as exported, not live.",
    agendaEmpty = "No upcoming items in this export.",
    agendaRow = "%s · %s · %s · %s",
    agendaTimeFormat = "%Y-%m-%d %H:%M",
    agendaTimeFallback = "%s (UTC epoch seconds)",
    agendaLoginEnable = "Enable cached agenda login notice",
    agendaLoginDisable = "Disable cached agenda login notice",
    agendaLoginMessage = "%d agenda items due within 24h",
    agendaKinds = {
        ["profession-cooldown"] = "Profession cooldown", ["lockout-reset"] = "Lockout reset",
        ["mail-expiry"] = "Mail expiry", reminder = "Reminder", ["gold-goal"] = "Gold goal deadline",
    },
    agendaStatuses = {
        ["not-ready"] = "Not ready", locked = "Locked", upcoming = "Upcoming", stale = "Stale snapshot",
        snoozed = "Snoozed", scheduled = "Scheduled",
    },
    shopping = "Shopping",
    shoppingUnavailable = "Cached shopping list unavailable",
    shoppingCachedAt = "Cached shopping list · generated %s",
    shoppingCacheNotice = "Workshop uses an unverified fixture catalog. Bag gains (including transfers) reduce the amount left. Other stock and prices are not live.",
    shoppingAuctionHouse = "Auction house open · use this list for manual purchases.",
    shoppingEmpty = "Nothing to buy in this export.",
    shoppingRow = "%s · item %d",
    shoppingRemaining = "%.0f remaining · %.0f planned · %.0f observed",
    shoppingComplete = "Covered by current bags",
    shoppingSnapshotOnly = "Exported quantity · live bag comparison unavailable",
    shoppingMaxPrice = "Max unit price at export: %.0f copper",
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
