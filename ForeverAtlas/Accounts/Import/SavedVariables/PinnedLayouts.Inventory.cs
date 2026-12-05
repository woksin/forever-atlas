namespace ForeverAtlas.Accounts.Import.SavedVariables;

static partial class PinnedLayouts
{
    static readonly string[][] _dataStoreModules =
    [
        ["DataStore_CharacterIDs"],
        ["DataStore_Containers_Characters", "DataStore_Containers_Banks"],
        ["DataStore_Characters_Info"],
        ["DataStore_Mails_Characters"],
        ["DataStore_Auctions_Characters", "DataStore_Auctions_AuctionsList"],
        ["DataStore_Currencies_Characters"]
    ];

    static Layout[] InventoryLayouts() =>
    [
        Single("bagsync", "BagSync", "BagSyncDB", CheckBagSync),
        Single("syndicator", "Syndicator", "SYNDICATOR_DATA", CheckSyndicator),
        new("datastore", "DataStore", [.. _dataStoreModules.SelectMany(group => group)], CheckDataStore),
        Single("journalator", "Journalator", "JOURNALATOR_LOGS", CheckJournalator),
        Single("questie", "Questie", "QuestieConfig", root => root.Field("char").Rows(character =>
            character.Table(row => row.Field("complete").Rows(quest => quest.Boolean(), "integer", optional: true)), "string")),
        Single("restedxp", "RestedXP", "RXPCTrackingData", CheckRestedXp)
    ];

    static void CheckBagSync(LayoutShape root)
    {
        IntegerVersion(3)(root.Field("forceDBReset§"));
        root.Rows(realm => realm.Rows(character => character.Table(row =>
        {
            foreach (var field in new[] { "bag", "bank" }) row.Field(field).Rows(container =>
                container.Rows(item => item.BagSyncItem(), "integer"), "integer", optional: true);
            row.Field("mailbox").Rows(item => item.BagSyncItem(), "integer", optional: true);
            row.Field("auction").Table(auction =>
            {
                auction.Field("bag").Rows(item => item.BagSyncItem(), "integer", optional: true);
                auction.Field("lastscan").Integer(optional: true);
            }, optional: true);
            row.Field("money").Integer(optional: true);
            row.Field("currency").Rows(currency => currency.Table(entry => entry.Field("count").Integer()), "integer", optional: true);
        }), useKey: key => key is LuaString { Value: var name } && !name.Contains('©')),
            useKey: key => key is LuaString { Value: var name } && !name.Contains('§'));
    }

    static void CheckSyndicator(LayoutShape root)
    {
        IntegerVersion(1, 2)(root.Field("Version"));
        root.Field("Characters").Rows(character => character.Table(row =>
        {
            row.Field("details").Table(details =>
            {
                details.Field("character").Text(optional: true);
                details.Field("realm").Text(optional: true);
                details.Field("className").Text(optional: true);
                details.Field("faction").Text(optional: true);
            }, optional: true);
            foreach (var field in new[] { "bags", "bank" }) row.Field(field).Rows(Slots, "integer", optional: true);
            row.Field("bankTabs").Rows(tab => tab.Table(entry => entry.Field("slots").Table(_ => Slots(entry.Field("slots")))), "integer", optional: true);
            foreach (var field in new[] { "mail", "auctions" }) row.Field(field).Rows(item => item.Table(Item), "integer", optional: true);
            row.Field("money").Integer(optional: true);
            row.Field("currencies").Rows(currency => currency.Integer(), "integer", optional: true);
        }), "string");

        static void Slots(LayoutShape slots) => slots.Rows(slot => slot.Table(entry =>
        {
            if (!entry.IsEmptyTable) Item(entry);
        }), "integer", optional: true);
        static void Item(LayoutShape entry)
        {
            Fields(entry, integers: ["itemID", "itemCount"]);
            entry.Field("auctionID").Integer(optional: true);
            entry.Field("expirationTime").Integer(optional: true);
        }
    }

    static void CheckJournalator(LayoutShape root)
    {
        IntegerVersion(1)(root.Field("Version"));
        foreach (var section in new[] { "Invoices", "Failures", "Posting" })
            root.Field(section).Rows(entry => entry.Table(row =>
            {
                var kind = row.Field(section == "Invoices" ? "invoiceType" : "failedType");
                if (section != "Posting") kind.Text();
                if (section == "Invoices" && !kind.Is(new LuaString("buyer")) && !kind.Is(new LuaString("seller"))) return;
                if (section == "Failures" && !kind.Is(new LuaString("expired")) && !kind.Is(new LuaString("cancelled"))) return;
                row.Field("source").Table(source => Fields(source, ["character", "realm"]));
                row.EitherField(["itemName", "itemLink"], "string");
                row.Field("itemLink").Text(optional: true);
                row.Field("itemName").Text(optional: true);
                row.Field("time").Integer();
                row.Field("count").Integer(optional: section == "Invoices");
                if (section == "Invoices") row.Field("value").Integer();
                foreach (var field in new[] { "buyout", "bid", "deposit", "consignment" }) row.Field(field).Integer(optional: true);
            }), "integer", optional: true);
    }

    static void CheckRestedXp(LayoutShape root)
    {
        root.Field("profileKeys").Rows(binding => binding.Text(), "string");
        root.Field("profiles").Rows(profile => profile.Table(row =>
        {
            row.Field("trackedGuid").Text();
            row.Field("levelsArchive").Table(optional: true);
            row.Field("levels").Rows(level => level.Table(entry => entry.Field("quests").Rows(zone =>
                zone.Rows(quest => quest.Integer(), "integer"), "string", optional: true)), "integer", optional: true);
        }), "string");
    }

    static void CheckDataStore(IReadOnlyDictionary<string, LuaValue> values, List<LayoutDifference> differences)
    {
        var groups = _dataStoreModules.Where(group => group.Any(values.ContainsKey)).ToArray();
        if (groups.Length == 0)
        {
            LayoutShape.Add(new("DataStore_*", "table", "missing"), differences);
            return;
        }
        foreach (var name in groups.SelectMany(group => group))
            LayoutShape.Root(name, values, differences).Table(row => CheckDataStoreModule(name, row));
    }

    static void CheckDataStoreModule(string name, LayoutShape module)
    {
        if (name == "DataStore_CharacterIDs")
        {
            module.Field("Set").Rows(id => id.Integer(), "string");
            module.Field("List").Rows(id => id.Text(), "integer");
            return;
        }
        module.Rows(character => character.Table(row =>
        {
            switch (name)
            {
                case "DataStore_Containers_Characters":
                    row.Field("Containers").Rows(bag => bag.Table(container => CheckDataStoreSlots(container, "info")), "integer", optional: true);
                    break;
                case "DataStore_Containers_Banks": CheckDataStoreSlots(row, "freeslots"); break;
                case "DataStore_Characters_Info": row.Field("money").Integer(optional: true); break;
                case "DataStore_Mails_Characters":
                    row.Field("Mails").Rows(mail => mail.Table(attachment =>
                    {
                        attachment.Field("itemID").Integer();
                        attachment.Field("count").Integer();
                        attachment.Field("link").Text();
                    }), "integer", optional: true);
                    break;
                case "DataStore_Auctions_Characters": row.Field("lastAuctionsScan").Integer(optional: true); break;
                case "DataStore_Auctions_AuctionsList": row.Rows(auction => auction.EncodedRow(IsDataStoreAuction), "integer"); break;
                case "DataStore_Currencies_Characters": row.Field("Totals").Rows(total => total.Integer(), "integer", optional: true); break;
            }
        }), "integer");
    }

    static bool IsDataStoreAuction(string text)
    {
        var fields = text.Split('|', 9);
        return fields is ["0" or "1", _, _, _, _, _, _, _] && new[] { 1, 2, 5, 7 }
            .All(index => long.TryParse(fields[index], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out _));
    }

    static void CheckDataStoreSlots(LayoutShape container, string marker)
    {
        var scanned = container.Field(marker);
        scanned.Integer(optional: true);
        if (scanned.IsMissing) return;
        container.Field("items").Rows(item => item.Integer(), "integer");
        container.Field("links").Rows(link => link.Text(), "integer");
    }
}
