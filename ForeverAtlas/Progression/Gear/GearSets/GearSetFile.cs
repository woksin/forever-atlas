using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Progression.Gear.GearSets;

/// <summary>
/// A per-character ItemRack or Outfitter SavedVariables file read into gear sets. Neither file names its
/// character or records when a set was saved, so the importer chooses the character and no observation time is kept.
/// </summary>
/// <param name="Source">The addon the file belongs to.</param>
/// <param name="Sets">The sets found, in name order.</param>
/// <param name="Skipped">Sets or slots left out, by reason.</param>
public sealed record GearSetFile(GearSetAddon Source, IReadOnlyList<ObservedGearSet> Sets, IReadOnlyList<GearSetSkipped> Skipped)
{
    /// <summary>Rottenbeer/ItemRack at tag 4.23.</summary>
    public const string ItemRackRevision = "Rottenbeer/ItemRack@a36c7fc17a5cf1e2ae2a52d9c8ce2c186126f68e";

    /// <summary>gogo1951/Outfitter, TOC version 5.5.3.15.</summary>
    public const string OutfitterRevision = "gogo1951/Outfitter@a21acea1fb1be3ccd37fcbcaee9973a321862283";

    public const string ItemRackSchema = "ItemRackUser.Sets[name].equip[0..19] = \"itemId:…\" item string, or 0 for an empty slot; names starting with ~ are internal";
    public const string OutfitterSchema = "gOutfitter_Settings.Version = 22; .Outfits[category][n].Name, .StoredInEM, .Items[slotName].Code (0 = empty slot)";

    public const int MaxSets = 200;
    public const int MaxNameLength = 64;
    public const int HighestSlot = 19;
    const long OutfitterSettingsVersion = 22;

    // Slot names as Outfitter writes them, mapped to the client's inventory slot numbers that ItemRack uses as keys.
    static readonly Dictionary<string, int> _outfitterSlots = new(StringComparer.Ordinal)
    {
        ["HeadSlot"] = 1, ["NeckSlot"] = 2, ["ShoulderSlot"] = 3, ["ShirtSlot"] = 4, ["ChestSlot"] = 5, ["WaistSlot"] = 6,
        ["LegsSlot"] = 7, ["FeetSlot"] = 8, ["WristSlot"] = 9, ["HandsSlot"] = 10, ["Finger0Slot"] = 11, ["Finger1Slot"] = 12,
        ["Trinket0Slot"] = 13, ["Trinket1Slot"] = 14, ["BackSlot"] = 15, ["MainHandSlot"] = 16, ["SecondaryHandSlot"] = 17,
        ["RangedSlot"] = 18, ["TabardSlot"] = 19
    };

    public static Result<GearSetFile, ValidationResult> Parse(string content)
    {
        var parsed = LuaDataParser.Parse(content, LuaParseLimits.Default);
        if (parsed.Error is { } error)
        {
            return ValidationResult.Error(
                $"Could not read literal SavedVariables data at line {error.Line}, column {error.Column} ({error.Reason}).",
                ["Content"]);
        }

        if (PinnedLayouts.Refusal(parsed.Values!, "itemrack", "outfitter") is { } drift) return drift;

        var skipped = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var sets = new List<ObservedGearSet>();
        GearSetAddon source;
        if (parsed.Values!.GetValueOrDefault("ItemRackUser") is LuaTable itemRack)
        {
            source = GearSetAddon.ItemRack;
            ReadItemRack(itemRack, sets, skipped);
        }
        else if (parsed.Values!.GetValueOrDefault("gOutfitter_Settings") is LuaTable outfitter)
        {
            source = GearSetAddon.Outfitter;
            if (!outfitter.TryGetField("Version", out var version) || version is not LuaNumber { Integer: OutfitterSettingsVersion })
            {
                return ValidationResult.Error(
                    $"Only Outfitter settings version {OutfitterSettingsVersion} has been verified. Log in with a current Outfitter and choose the file again.",
                    ["Content"]);
            }

            ReadOutfitter(outfitter, sets, skipped);
        }
        else
        {
            return ValidationResult.Error(
                "Choose the character's ItemRack.lua or Outfitter.lua from its own SavedVariables folder (WTF/Account/<account>/<realm>/<character>/SavedVariables).",
                ["Content"]);
        }

        if (sets.Count > MaxSets)
        {
            return ValidationResult.Error($"The file has more than {MaxSets} gear sets, which is more than can be imported.", ["Content"]);
        }

        return new GearSetFile(source, [.. sets.OrderBy(set => set.Name, StringComparer.Ordinal)],
            [.. skipped.Select(pair => new GearSetSkipped(pair.Key, pair.Value))]);
    }

    static void ReadItemRack(LuaTable user, List<ObservedGearSet> sets, SortedDictionary<string, int> skipped)
    {
        if (!user.TryGetField("Sets", out var value) || value is not LuaTable table) return;
        foreach (var entry in table.Entries)
        {
            // ItemRack keeps its own working sets under names that start with ~.
            if (entry.Key is LuaString { Value: ['~', ..] }) continue;
            if (entry.Key is not LuaString { Value: var name } || entry.Value is not LuaTable set ||
                !set.TryGetField("equip", out var equip) || equip is not LuaTable items)
            {
                Skip(skipped, "Malformed set");
                continue;
            }

            var slots = new Dictionary<int, int?>();
            foreach (var item in items.Entries)
            {
                if (item.Key is LuaNumber { Integer: >= 0 and <= HighestSlot and var slot } && ItemRackItem(item.Value, out var itemId))
                    slots[(int)slot] = itemId;
                else
                    Skip(skipped, "Unreadable slot");
            }

            Add(sets, skipped, name, slots);
        }
    }

    // An ItemRack slot is the item string without its "item:" prefix, so the item id is the leading number. 0 means empty.
    static bool ItemRackItem(LuaValue value, out int? itemId)
    {
        itemId = null;
        if (value is LuaNumber { Integer: 0 }) return true;
        if (value is not LuaString { Value: var text }) return false;
        var end = text.IndexOf(':');
        var digits = end < 0 ? text : text[..end];
        if (digits.Length is 0 or > 10 || !digits.All(char.IsAsciiDigit) || !int.TryParse(digits, out var id) || id <= 0) return false;
        itemId = id;
        return true;
    }

    static void ReadOutfitter(LuaTable settings, List<ObservedGearSet> sets, SortedDictionary<string, int> skipped)
    {
        if (!settings.TryGetField("Outfits", out var value) || value is not LuaTable categories) return;
        foreach (var outfit in categories.Entries.SelectMany(category => category.Value is LuaTable outfits ? outfits.Entries : []))
        {
            if (outfit.Value is not LuaTable row || !row.TryGetField("Name", out var nameValue) || nameValue is not LuaString { Value: var name })
            {
                Skip(skipped, "Malformed set");
                continue;
            }
            if (row.TryGetField("StoredInEM", out var stored) && stored is LuaBoolean { Value: true })
            {
                Skip(skipped, "Stored in the game's equipment manager");
                continue;
            }
            if (!row.TryGetField("Items", out var itemsValue) || itemsValue is not LuaTable items)
            {
                Skip(skipped, "Malformed set");
                continue;
            }

            var slots = new Dictionary<int, int?>();
            foreach (var item in items.Entries)
            {
                if (item.Key is LuaString { Value: var slotName } && _outfitterSlots.TryGetValue(slotName, out var slot) &&
                    item.Value is LuaTable info && info.TryGetField("Code", out var code) &&
                    code is LuaNumber { Integer: >= 0 and <= int.MaxValue and var itemId })
                    slots[slot] = itemId == 0 ? null : (int)itemId;
                else
                    Skip(skipped, "Unreadable slot");
            }

            Add(sets, skipped, name, slots);
        }
    }

    static void Add(List<ObservedGearSet> sets, SortedDictionary<string, int> skipped, string name, Dictionary<int, int?> slots)
    {
        name = name.Trim();
        if (name.Length is 0 or > MaxNameLength || name.Any(char.IsControl))
        {
            Skip(skipped, "Unusable set name");
        }
        else if (slots.Count == 0)
        {
            Skip(skipped, "Set without readable slots");
        }
        else
        {
            sets.Add(new(name, [.. slots.OrderBy(pair => pair.Key).Select(pair => new GearSetSlot(pair.Key, pair.Value))]));
        }
    }

    static void Skip(SortedDictionary<string, int> skipped, string label) => skipped[label] = skipped.GetValueOrDefault(label) + 1;
}

/// <summary>
/// Sets or slots that were left out, with the reason as a label, and how many.
/// </summary>
public record GearSetSkipped(string Label, int Count);
