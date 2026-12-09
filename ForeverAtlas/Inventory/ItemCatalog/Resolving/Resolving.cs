using System.Globalization;
using System.Text.RegularExpressions;
using Cratis.Arc.Queries;
using Cratis.Arc.Queries.ModelBound;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.ItemCatalog.Resolving;

/// <summary>
/// A one-time interpretation of the bounded term in one workspace. An extracted ID is not necessarily observed.
/// </summary>
[ReadModel]
public partial record ItemPasteResolution(WorkspaceId WorkspaceId, string Term, string Status, string Kind, int? ItemId = null, string? Name = null)
{
    const int MaxPasteLength = 512;

    [QueryHttpMethodAttribute(QueryHttpMethod.Query)]
    public static async Task<ItemPasteResolution> ResolvePastedItem(WorkspaceId workspaceId, string? pastedItem, IReadModels models)
    {
        workspaceId ??= WorkspaceId.NotSet;
        var term = pastedItem?.Trim() ?? string.Empty;
        if (term.Length is 0 or > MaxPasteLength || term.Any(char.IsControl))
            return new(workspaceId, term.Length <= MaxPasteLength ? term : string.Empty, "invalid", "invalid");

        var (kind, idText) = Identify(term);
        int? id = null;
        if (idText is not null)
        {
            if (!int.TryParse(idText, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) || parsed <= 0)
                return new(workspaceId, term, "invalid", kind);
            id = parsed;
        }
        else if (term.Contains('|') || term.StartsWith("item:", StringComparison.OrdinalIgnoreCase))
        {
            return new(workspaceId, term, "invalid", kind);
        }

        if (workspaceId == WorkspaceId.NotSet ||
            await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false })
            return new(workspaceId, term, "unavailable", kind);

        if (id is { } itemId)
        {
            var item = await models.GetInstanceById<ItemInfo>(ItemInfoId.For(workspaceId, itemId).Value);
            return item is not null && item.WorkspaceId == workspaceId && item.Observation.ItemId == itemId
                ? new(workspaceId, term, "resolved", kind, itemId, item.Observation.Name)
                : new(workspaceId, term, "unknown", kind, itemId);
        }

        var matches = (await models.Current<ItemInfo>(item => item.WorkspaceId == workspaceId))
            .Select(item => item.Observation)
            .Where(item => string.Equals(item.Name.Trim(), term, StringComparison.OrdinalIgnoreCase))
            .DistinctBy(item => item.ItemId).Take(2).ToArray();
        return matches.Length switch
        {
            1 => new(workspaceId, term, "resolved", kind, matches[0].ItemId, matches[0].Name),
            0 => new(workspaceId, term, "unknown", kind),
            _ => new(workspaceId, term, "ambiguous", kind),
        };
    }

    internal static (string Kind, string? IdText) Identify(string term)
    {
        if (term.All(char.IsAsciiDigit)) return ("id", term);
        var link = ItemLink().Match(term);
        if (link.Success) return ("link", link.Groups["id"].Value);
        var itemString = ItemString().Match(term);
        return itemString.Success ? ("itemstring", itemString.Groups["id"].Value) : ("name", null);
    }

    // Only the first numeric field identifies the base item. Modifiers and the link caption are not evidence.
    [GeneratedRegex(@"\A(?:\|c[0-9a-f]{8})?\|Hitem:(?<id>[0-9]+)(?::(?:-?[0-9]+)?)*\|h\[[^|]*\]\|h(?:\|r)?\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ItemLink();

    [GeneratedRegex(@"\Aitem:(?<id>[0-9]+)(?::(?:-?[0-9]+)?)*\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ItemString();
}
