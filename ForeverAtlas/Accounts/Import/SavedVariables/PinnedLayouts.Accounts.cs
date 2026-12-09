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

    internal static Layout AtlasFarmLayout { get; } = Single("forever-atlas-addon", "Forever Atlas addon", "ForeverAtlasDB", root =>
    {
        IntegerVersion(1)(root.Field("schema"));
        Fields(root, ["accountToken", "deviceId"]);
        root.Field("characters").Rows(character => character.Table(), "string");
        // The container and indexes are validated as a unit. Individual sessions can be skipped.
        root.Field("sessions").Rows(session => session.Table(), "integer", optional: true);
    });

    static void CheckAtlas(IReadOnlyDictionary<string, LuaValue> values, List<LayoutDifference> differences)
    {
        LayoutShape.Root("ForeverAtlasDB", values, differences).Table(root =>
        {
            IntegerVersion(1)(root.Field("schema"));
            Fields(root, ["addonVersion", "accountToken", "deviceId", "gameBuild"], ["exportGeneration", "exportedAt"]);
            root.Field("items").Table(items =>
            {
                var version = items.Field("version");
                if (version.Is(new LuaNumber(2)) || version.Is(new LuaNumber(3))) items.Field("byId").Table();
            }, optional: true);
            root.Field("lootLog").Table(log =>
            {
                if (log.Field("version").Is(new LuaNumber(Farming.LootLog.LootLogExport.CurrentVersion))) log.Field("windows").Table();
            }, optional: true);
            root.Field("characters").Rows(character => character.Table(row => Fields(row, ["name"], ["observedAt"])), "string");
        });
        // The reader owns optional sections and fields (including repair quotes and stack vendor prices) and whether malformed data is fatal.
        if (differences.Count == 0 && ForeverAtlasSavedVariablesNormalizer.Normalize(values).Difference is { } difference)
            LayoutShape.Add(difference, differences);
    }

    static void CheckAlts(LayoutShape root)
    {
        IntegerVersion(1, 2)(root.Field("v"));
        // Mirrors, non-table entries and rows without identity or a usable timestamp are skipped by the reader.
        root.Field("chars").Table();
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
        global.Field("versions").Version(NovaSavedVariablesNormalizer.IsPinnedVersionMarker);
        if (global.TableValue is not { } table) return;
        if (!NovaSavedVariablesNormalizer.IsPinnedVersion(table)) return;
        if (NovaSavedVariablesNormalizer.DescribeHardFailure(table) is { } difference) global.Add(difference);
    });

    static void CheckWorldBuffs(LayoutShape root) => root.Field("global").Table(global =>
    {
        if (global.TableValue is not { } table || NovaWorldBuffsSavedVariablesNormalizer.HasCharacterBuckets(table)) return;
        // Only the absence of every qualifying bucket is a structural failure. Bad or missing `lo` and timer fields are skipped.
        global.Add(new("NWBdatabase.global[*][*].myChars", "table", "missing"));
    });
}
