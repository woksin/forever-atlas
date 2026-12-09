using System.Globalization;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.ItemCatalog.Resolving;
using ForeverAtlas.Market.Providers.Auctionator;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.ShoppingLists.Previewing;

public record ShoppingListPreview(ShoppingListPreviewList[] Lists);

public record ShoppingListPreviewList(string Name, ShoppingListPreviewItem[] Items);

public record ShoppingListPreviewItem(string Source, int? ItemId, string? ItemName, bool Observed, int? Quantity);

/// <summary>Reviews private list inputs against the chosen workspace's catalog without writing events.</summary>
[Command]
public record PreviewShoppingLists(WorkspaceId WorkspaceId, [property: NotAudited] string Content, bool SavedVariables)
{
    [Unprotected("Preview does not append events; each destination validates the later edit.")]
    public async Task<Result<ShoppingListPreview, ValidationResult>> Provide(IReadModels models, CancellationToken cancellationToken)
    {
        var workspace = await models.GetInstanceById<WorkspaceContents>(WorkspaceId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        if (workspace is not { IsDeleted: false, IsDemo: false })
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);

        AuctionatorShoppingList[] lists;
        try
        {
            lists = SavedVariables ? AuctionatorShoppingLists.FromSavedVariables(Content) : AuctionatorShoppingLists.FromExport(Content);
        }
        catch (InvalidDataException error)
        {
            return ValidationResult.Error(error.Message, [nameof(Content)]);
        }

        var catalog = (await models.Current<ItemInfo>(item => item.WorkspaceId == WorkspaceId).WaitAsync(cancellationToken))
            .Select(item => item.Observation).ToArray();
        var byId = catalog.ToLookup(item => item.ItemId);
        var byName = catalog.ToLookup(item => item.Name.Trim(), StringComparer.OrdinalIgnoreCase);
        return new ShoppingListPreview([.. lists.Select(list => new ShoppingListPreviewList(list.Name,
            [.. list.Entries.Select(entry => ResolveEntry(entry, byId, byName))]))]);
    }

    public ShoppingListPreview Handle(ShoppingListPreview preview) => preview;

    static ShoppingListPreviewItem ResolveEntry(string entry, ILookup<int, ItemInfoObservation> byId, ILookup<string, ItemInfoObservation> byName)
    {
        var (term, identifiesItem, quantity) = AuctionatorShoppingLists.ReadEntry(entry);
        var unresolved = new ShoppingListPreviewItem(entry, null, null, false, quantity);
        if (!identifiesItem) return unresolved;

        var (_, idText) = ItemPasteResolution.Identify(term);
        if (idText is not null)
        {
            if (!int.TryParse(idText, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0) return unresolved;
            var observed = byId[id].FirstOrDefault();
            return new(entry, id, observed?.Name, observed is not null, quantity);
        }

        if (term.Contains('|') || term.StartsWith("item:", StringComparison.OrdinalIgnoreCase)) return unresolved;
        var matches = byName[term].DistinctBy(item => item.ItemId).Take(2).ToArray();
        return matches.Length == 1 ? new(entry, matches[0].ItemId, matches[0].Name, true, quantity) : unresolved;
    }
}

public class PreviewShoppingListsValidator : CommandValidator<PreviewShoppingLists>
{
    public PreviewShoppingListsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Content).NotEmpty().Must((command, content) => content is not null &&
            content.Length <= (command.SavedVariables ? LuaParseLimits.Default.MaxInputBytes : AuctionatorShoppingLists.MaxExportBytes))
            .WithMessage("The Auctionator input exceeds its size limit.");
    }
}
