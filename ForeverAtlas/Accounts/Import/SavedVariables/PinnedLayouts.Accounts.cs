namespace ForeverAtlas.Accounts.Import.SavedVariables;

static partial class PinnedLayouts
{
    internal static readonly string[] AccountAdapterIds = ["forever-atlas-addon", "alts-forever", "altstable", "nova-instance-tracker", "novaworldbuffs"];

    static Layout[] AccountLayouts() =>
    [
        new("forever-atlas-addon", "Forever Atlas addon", ["ForeverAtlasDB"], CheckAtlas),
        Single("alts-forever", "Alts Forever", "AltsForeverDB", CheckAlts),
        Single("altstable", "AltStable", "AltStableDB", CheckAltStable),
        Single("nova-instance-tracker", "Nova Instance Tracker", "NITdatabase", CheckNova),
        Single("novaworldbuffs", "NovaWorldBuffs", "NWBdatabase", CheckWorldBuffs)
    ];

    static void CheckAtlas(IReadOnlyDictionary<string, LuaValue> values, List<LayoutDifference> differences)
    {
        LayoutShape.Root("ForeverAtlasDB", values, differences).Table(root =>
        {
            IntegerVersion(1)(root.Field("schema"));
            Fields(root, ["addonVersion", "accountToken", "deviceId", "gameBuild"], ["exportGeneration", "exportedAt"]);
            root.Field("items").Table(items =>
            {
                IntegerVersion(2, 3)(items.Field("version"));
                items.Field("byId").Table();
            }, optional: true);
            root.Field("lootLog").Table(log =>
            {
                IntegerVersion(Farming.LootLog.LootLogExport.CurrentVersion)(log.Field("version"));
                log.Field("windows").Table();
            }, optional: true);
            root.Field("characters").Rows(character => character.Table(row =>
            {
                Fields(row, ["name"], ["observedAt"]);
                row.Field("sections").Table(sections =>
                {
                    sections.Field("recipes").Table(section => OptionalVersion(section.Field("version"), 1, 2), optional: true);
                    sections.Field("auctionMail").Table(section => OptionalVersion(section.Field("version"), 1, ExportedAuctionMail.CurrentVersion), optional: true);
                    sections.Field("outgoingMail").Table(section => IntegerVersion(ExportedOutgoingMail.CurrentVersion)(section.Field("version")), optional: true);
                }, optional: true);
            }), "string");
            root.Field("sessions").Rows(session => session.Table(row =>
            {
                Fields(row, ["id", "characterKey"], ["startedAt", "endedAt", "elapsedSeconds"]);
                row.Field("loot").Rows(loot => loot.Table(item => Fields(item, integers: ["itemId", "quantity"])), "integer", optional: true);
                row.Field("note").Text(optional: true);
                row.Field("rawCopper").Integer(optional: true);
                row.Field("manualCostCopper").Integer(optional: true);
            }), "integer", optional: true);
        });
        if (differences.Count == 0 && ForeverAtlasSavedVariablesNormalizer.Normalize(values).Difference is { } difference)
            LayoutShape.Add(difference, differences);
    }

    static void OptionalVersion(LayoutShape field, params long[] supported) =>
        field.Version(value => value is LuaNumber { Integer: { } version } && supported.Contains(version), optional: true);

    static void CheckAlts(LayoutShape root)
    {
        IntegerVersion(1, 2)(root.Field("v"));
        root.Field("account").Text(optional: true);
        root.Field("legacyPool").Integer(optional: true);
        root.Field("rulesets").Rows(rule => rule.Text(), "string", optional: true);
        root.Field("syncWith").Table(optional: true);
        root.Field("chars").Rows(character => character.Table(row =>
        {
            row.EitherField(["updated", "seen", "bankAt"], "integer");
            foreach (var field in new[] { "updated", "seen", "bankAt", "money", "level", "legacySpent", "wellRested" }) row.Field(field).Integer(optional: true);
            foreach (var field in new[] { "name", "realm", "class", "faction", "account" }) row.Field(field).Text(optional: true);
            foreach (var field in new[] { "bags", "bank" }) row.Field(field).Rows(item => item.Integer(), "integer", optional: true);
            row.Field("gear").Rows(item => item.Text(), "integer", optional: true);
            foreach (var field in new[] { "saves", "profs", "profMax" }) row.Field(field).Rows(entry => entry.Integer(), "string", optional: true);
            row.Field("runs").Rows(run => run.Table(entry =>
            {
                entry.Field("at").Integer();
                entry.Field("map").Integer(optional: true);
                entry.Field("name").Text(optional: true);
            }), "integer", optional: true);
        }), "string");
    }

    static void CheckAltStable(LayoutShape root) => root.Rows(character => character.Table(row =>
    {
        row.Field("scannedHere").Boolean(optional: true);
        if (!row.Field("scannedHere").Is(new LuaBoolean(true))) return;
        Fields(row, ["name"], ["lastUpdate"]);
        row.Rows(save => save.Text(), useKey: key => key is LuaString { Value: var name } &&
            name.StartsWith("si_", StringComparison.Ordinal) && !name.StartsWith("si_boss_", StringComparison.Ordinal));
    }), useKey: key => key is LuaString { Value: var name } && name.StartsWith("Player-", StringComparison.Ordinal));

    static void CheckNova(LayoutShape root) => root.Field("global").Table(global =>
    {
        global.Field("versions").Version(value => value is LuaTable
            { Entries: [{ Key: LuaNumber { Fractional: 2.38 }, Value: LuaNumber { Integer: > 0 } }] });
        global.Rows(bucket => bucket.Table(row =>
        {
            row.Field("instances").Rows(entry => entry.Table(item =>
            {
                item.Field("type").Text();
                item.Field("isPvp").Boolean(optional: true);
                if (item.Field("isPvp").Is(new LuaBoolean(true)) ||
                    !(item.Field("type").Is(new LuaString("party")) || item.Field("type").Is(new LuaString("raid")))) return;
                Fields(item, ["playerName"], ["enteredTime"]);
                item.Field("instanceName").Text(optional: true);
                item.Field("instanceID").Integer(optional: true);
                item.Field("difficultyID").Integer(optional: true);
            }), "integer", optional: true);
            row.Field("myChars").Rows(character => character.Table(fields =>
            {
                fields.Field("time").Integer(optional: true);
                fields.Field("savedInstances").Rows(save => save.Table(saved =>
                {
                    saved.Field("name").Text();
                    saved.Field("locked").Boolean();
                    saved.Field("resetTime").Integer(optional: true);
                    saved.Field("difficultyName").Text(optional: true);
                }), "integer", optional: true);
            }), "string", optional: true);
        }, optional: true), useKey: key => key is LuaString { Value: not "versions" });
    });

    static void CheckWorldBuffs(LayoutShape root)
    {
        root.Field("global").Rows(realm => realm.Rows(faction => faction.Table(bucket =>
        {
            var characters = bucket.Field("myChars");
            if (characters.IsMissing) return; // Release settings and buckets without player observations are not imported.
            characters.Rows(character => character.Table(row =>
            {
                row.Field("lo").Number();
                row.Field("buffs").Rows(buff => buff.Table(fields =>
                {
                    var track = fields.Field("track");
                    track.Boolean(optional: true);
                    if (!track.Is(new LuaBoolean(true))) return;
                    fields.Field("timeLeft").Number();
                    fields.Field("type").Text();
                    fields.Field("spellID").Integer(optional: true);
                }), "string", optional: true);
            }), "string");
            CheckTimerFields(bucket);
            bucket.Field("layers").Rows(storage => storage.Rows(layer => layer.Table(CheckTimerFields), "integer"), optional: true);
            bucket.Field("timerLog").Rows(timer => timer.Table(entry =>
            {
                entry.Field("type").Text();
                entry.Field("timestamp").Number();
                entry.Field("layerID").Integer(optional: true);
            }), "integer", optional: true);
        }), optional: true), optional: true);
    }

    static void CheckTimerFields(LayoutShape row)
    {
        foreach (var field in NovaWorldBuffsSavedVariablesNormalizer.TimerFields) row.Field(field).Number(optional: true);
    }
}
