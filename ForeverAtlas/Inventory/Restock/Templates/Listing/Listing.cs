using System.Reactive.Linq;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Inventory.Restock.Templates.Removing;
using ForeverAtlas.Inventory.Restock.Templates.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.Restock.Templates.Listing;

public record RestockTemplateId(Guid Value) : ConceptAs<Guid>(Value);

public record RestockTemplateTarget(int ItemId, int TargetQuantity, string? Note);

public record RestockTemplate(RestockTemplateId Id, string Name, string? Class, CharacterRole? Role, RestockTemplateTarget[] Items, DateTimeOffset SavedAt);

/// <summary>Player-authored templates, on the workspace stream; never copied into character profiles.</summary>
[ReadModel]
public record RestockTemplateBook(WorkspaceId Id, RestockTemplate[] Templates)
{
    internal const int MaximumTemplates = 30;
    internal const int MaximumItemsPerTemplate = 50;

    public static ISubject<IEnumerable<RestockTemplateBook>> RestockTemplatesInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<RestockTemplateBook>(book => book.Id == workspaceId);

    internal static IObservable<RestockTemplate[]> Observe(WorkspaceId workspaceId, IReadModels models) =>
        RestockTemplatesInWorkspace(workspaceId, models).Select(books => books.FirstOrDefault()?.Templates ?? []);

    internal static async Task<RestockTemplate[]> Load(WorkspaceId workspaceId, IReadModels models) =>
        (await models.GetInstanceById<RestockTemplateBook>(workspaceId.Value))?.Templates ?? [];

    public static RestockTemplateBook Reduce(RestockTemplateSaved saved, RestockTemplateBook? current, EventContext context)
    {
        var book = current ?? new RestockTemplateBook(new(Guid.Parse(context.EventSourceId.Value)), []);
        return book with
        {
            Templates = [.. book.Templates.Where(template => template.Id != saved.TemplateId),
                new(saved.TemplateId, saved.Name, saved.Class, saved.Role, saved.Items, context.Occurred)]
        };
    }

    public static RestockTemplateBook? Reduce(RestockTemplateRemoved removed, RestockTemplateBook? current) => current is null ? null : current with
    {
        Templates = [.. current.Templates.Where(template => template.Id != removed.TemplateId)]
    };

    public static RestockTemplateBook? Reduce(WorkspaceDeleted deleted, RestockTemplateBook? current) => null;
}
