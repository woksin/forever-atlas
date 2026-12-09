using Cratis.Arc.Validation;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

/// <summary>Dispatches only to explicit contracts pinned to an upstream version. Does not discover or reinterpret fields.</summary>
static partial class PinnedLayouts
{
    internal sealed record Layout(string Id, string Name, string[] Roots, Action<IReadOnlyDictionary<string, LuaValue>, List<LayoutDifference>> Check);
    static readonly Lazy<Layout[]> _layouts = new(() => [.. AccountLayouts(), .. InventoryLayouts(), .. OtherLayouts(), .. LootLayouts()]);

    internal static Layout? For(string id) => _layouts.Value.FirstOrDefault(layout => layout.Id == id);

    internal static bool RecognizesAny(IReadOnlyDictionary<string, LuaValue> values) =>
        _layouts.Value.Any(layout => layout.Roots.Any(values.ContainsKey));

    internal static Layout? Identify(IReadOnlyDictionary<string, LuaValue> values, params string[] allowed)
    {
        var matches = _layouts.Value.Where(layout => (allowed.Length == 0 || allowed.Contains(layout.Id)) && layout.Roots.Any(values.ContainsKey)).Take(2).ToArray();
        return matches.Length == 1 ? matches[0] : null;
    }

    internal static LayoutDifference[] Check(Layout layout, IReadOnlyDictionary<string, LuaValue> values)
    {
        var differences = new List<LayoutDifference>();
        layout.Check(values, differences);
        return [.. differences];
    }

    internal static ValidationResult? Refusal(IReadOnlyDictionary<string, LuaValue> values, params string[] allowed)
    {
        var layout = allowed.Length == 1 ? For(allowed[0]) : Identify(values, allowed);
        return Refusal(layout, values);
    }

    internal static ValidationResult? Refusal(Layout? layout, IReadOnlyDictionary<string, LuaValue> values) =>
        layout is not null && Check(layout, values) is { Length: > 0 } differences
            ? ValidationResult.Error(Message(layout, differences), ["Content"])
            : null;

    internal static Layout? IdentifyFarm(IReadOnlyDictionary<string, LuaValue> values, string? expectedId = null)
    {
        var layout = Identify(values, "forever-atlas-addon", "lootappraiser-reloaded");
        // A filename hint can diagnose an absent root, but cannot choose between two present roots.
        if (layout is null && (values.ContainsKey("ForeverAtlasDB") || values.ContainsKey("LALootDB"))) return null;
        return (layout?.Id ?? expectedId) switch
        {
            "forever-atlas-addon" => AtlasFarmLayout,
            "lootappraiser-reloaded" => For("lootappraiser-reloaded"),
            _ => null
        };
    }

    internal static string Message(Layout layout, LayoutDifference[] differences) =>
        $"{layout.Name}: SavedVariables layout changed. {string.Join("; ", differences.Select(difference => $"{difference.Path} ({difference.Expected} → {difference.Actual})"))}";

    static Layout Single(string id, string name, string root, Action<LayoutShape> check) =>
        new(id, name, [root], (values, differences) => LayoutShape.Root(root, values, differences).Table(check));

    static Layout Several(string id, string name, string[] roots, Action<string, LayoutShape> check) =>
        new(id, name, roots, (values, differences) =>
        {
            if (!roots.Any(values.ContainsKey))
                LayoutShape.Add(new(string.Join(" | ", roots), "table", "missing"), differences);
            foreach (var root in roots.Where(values.ContainsKey)) LayoutShape.Root(root, values, differences).Table(row => check(root, row));
        });

    static Action<LayoutShape> IntegerVersion(params long[] versions) =>
        row => row.Version(value => value is LuaNumber { Integer: { } version } && versions.Contains(version));

    static void Fields(LayoutShape row, string[]? text = null, string[]? integers = null, string[]? tables = null)
    {
        foreach (var field in text ?? []) row.Field(field).Text();
        foreach (var field in integers ?? []) row.Field(field).Integer();
        foreach (var field in tables ?? []) row.Field(field).Table();
    }
}
