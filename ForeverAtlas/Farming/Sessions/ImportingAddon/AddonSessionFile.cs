using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Farming.Sessions.Logging;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Farming.Sessions.ImportingAddon;

sealed record AddonSessionFile(IReadOnlyList<AddonFarmSessionReport> Sessions, IReadOnlyList<string> Warnings)
{
    const int HistoryLimit = 30;
    const int LootLimit = 64;
    const long MaxSafeLuaInteger = 9_007_199_254_740_991;

    internal static Result<AddonSessionFile, ValidationResult> Parse(WorkspaceId workspaceId, string content)
    {
        var parsed = LuaDataParser.Parse(content, LuaParseLimits.Default);
        if (parsed.Error is { } error)
        {
            return ValidationResult.Error(
                $"Could not read literal SavedVariables data at line {error.Line}, column {error.Column} ({error.Reason}).",
                ["Content"], state: error.Reason.ToString());
        }

        var assignments = parsed.Values!;
        if (PinnedLayouts.Refusal(PinnedLayouts.IdentifyFarm(assignments), assignments) is { } drift) return drift;

        try
        {
            var roots = (assignments.ContainsKey("AltsForeverDB"), assignments.GetValueOrDefault("ForeverAtlasDB"), assignments.GetValueOrDefault("LALootDB"));
            return roots switch
            {
                (false, LuaTable atlas, null) => Read(workspaceId, atlas),
                (false, null, LuaTable lootAppraiser) => LootAppraiserSessionHistory.Read(workspaceId, lootAppraiser),
                _ => ValidationResult.Error("Choose the ForeverAtlas.lua or LootAppraiserReloaded.lua SavedVariables file.", ["Content"])
            };
        }
        catch (InvalidSavedVariablesException invalid)
        {
            return ValidationResult.Error(invalid.Message, ["Content"]);
        }
    }

    static AddonSessionFile Read(WorkspaceId workspaceId, LuaTable table)
    {
        var warnings = new List<string>();
        var root = new SavedVariablesFields(table, "ForeverAtlasDB", warnings);
        if (root.Integer("schema") != 1)
        {
            throw root.Invalid("schema", "must be 1");
        }

        var account = BoundedText(root, "accountToken");
        var device = BoundedText(root, "deviceId");
        var characters = root.Characters();
        if (table.TryGetField("activeSession", out var active) && active is not LuaNil)
        {
            warnings.Add("The active or paused addon session is not imported. End it in the addon and save a new file.");
        }

        return FromReports(root.Array("sessions", ReadRow, HistoryLimit) ?? [], warnings);

        AddonFarmSessionReport? ReadRow(SavedVariablesFields row)
        {
            try
            {
                var key = BoundedText(row, "id");
                var characterKey = BoundedText(row, "characterKey");
                if (!characters.TryGetValue(characterKey, out var character))
                {
                    throw row.Invalid("characterKey", "must refer to a character in this file");
                }

                var sourceKey = ObservationIdentifier.For("forever-atlas-addon-session", workspaceId, account, device, key).ToString("N");
                var characterId = CharacterId.For(workspaceId, account, ForeverAtlasSavedVariablesNormalizer.SourceKeyFor(characterKey));
                return ReadSession(row, sourceKey, characterId, BoundedText(character, "name"));
            }
            catch (InvalidSavedVariablesException invalid)
            {
                warnings.Add(invalid.Message);
                return null;
            }
        }
    }

    internal static AddonSessionFile FromReports(IEnumerable<AddonFarmSessionReport?> reports, List<string> warnings)
    {
        var groups = reports.OfType<AddonFarmSessionReport>().GroupBy(report => report.SourceSessionKey).ToArray();
        if (groups.Any(group => group.Count() > 1))
        {
            warnings.Add("Repeated session identities in this file were skipped.");
        }

        return new([.. groups.Where(group => group.Count() == 1).Select(group => group.Single())], warnings);
    }

    static AddonFarmSessionReport ReadSession(SavedVariablesFields row, string sourceKey, CharacterId characterId, string characterName)
    {
        var (startedAt, endedAt, activeSeconds) = ReadTiming(row);
        var purse = row.OptionalInteger("rawCopper");
        if (purse is < -MaxSafeLuaInteger or > MaxSafeLuaInteger)
        {
            throw row.Invalid("rawCopper", "must be a signed integer within the safe Lua range");
        }

        var cost = row.OptionalInteger("manualCostCopper");
        if (cost is < 0 or > SessionLimits.MaxCopperPerEntry)
        {
            throw row.Invalid("manualCostCopper", "is outside the supported cost range");
        }

        var note = row.OptionalText("note");
        if (note?.Length > 180)
        {
            throw row.Invalid("note", "must be at most 180 characters");
        }

        var loot = row.Array("loot", ReadLoot, LootLimit) ?? [];
        if (loot.Select(line => line.ItemId).Distinct().Count() != loot.Length)
        {
            throw row.Invalid("loot", "must contain at most one row per item");
        }

        var moneyGap = row.OptionalBoolean("moneyGap") is true;
        return new(sourceKey, characterId, characterName, startedAt, endedAt, activeSeconds, purse, cost, loot, note,
            ObservationNotes(row, purse, loot.Length > 0, moneyGap)) { CoinMovement = CoinMovementFields.Read(row, purse, moneyGap) };
    }

    static (DateTimeOffset StartedAt, DateTimeOffset EndedAt, long ActiveSeconds) ReadTiming(SavedVariablesFields row)
    {
        if (row.OptionalInteger("runningSince") is not null)
        {
            throw row.Invalid("runningSince", "must be absent on a completed session");
        }

        var startedAt = row.Timestamp("startedAt");
        var endedAt = row.Timestamp("endedAt");
        var windowSeconds = (long)(endedAt - startedAt).TotalSeconds;
        if (startedAt <= DateTimeOffset.UnixEpoch || windowSeconds is <= 0 or > 86_400)
        {
            throw row.Invalid("endedAt", "must close a session of at most 24 hours that started after the Unix epoch");
        }

        var activeSeconds = row.Integer("elapsedSeconds");
        if (activeSeconds <= 0 || activeSeconds > windowSeconds)
        {
            throw row.Invalid("elapsedSeconds", "must be positive and fit within the session window");
        }

        return (startedAt, endedAt, activeSeconds);
    }

    static LoggedLoot ReadLoot(SavedVariablesFields row)
    {
        var itemId = row.PositiveInt32("itemId");
        var quantity = row.PositiveInt32("quantity");
        if (quantity > SessionLimits.MaxQuantityPerEntry)
        {
            throw row.Invalid("quantity", "is outside the supported loot range");
        }

        return new(itemId, FormattableString.Invariant($"Item {itemId}"), quantity);
    }

    static IReadOnlyList<string> ObservationNotes(SavedVariablesFields row, long? purse, bool hasLoot, bool moneyGap)
    {
        var notes = new List<string>
        {
            purse is { } delta
                ? FormattableString.Invariant($"Addon net purse movement: {delta} copper (not raw gold or sales).")
                : "Addon net purse movement was not observed."
        };
        if (moneyGap) notes.Add("Purse observations had gaps.");
        if (hasLoot) notes.Add("Loot lines are bag gains, not proof of drops.");
        if (row.OptionalBoolean("lootObserved") is not true) notes.Add("No bag comparison was reported.");
        if (row.OptionalBoolean("lootGap") is true) notes.Add("Bag observations had gaps.");
        if (row.OptionalBoolean("lootTruncated") is true) notes.Add("Bag gains were capped.");
        return notes;
    }

    static string BoundedText(SavedVariablesFields fields, string field) => fields.Text(field) is var value && value.Length <= 128
        ? value
        : throw fields.Invalid(field, "must be at most 128 characters");
}
