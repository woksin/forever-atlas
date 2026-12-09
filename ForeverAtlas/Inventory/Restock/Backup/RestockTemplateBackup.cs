using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Inventory.Restock.Templates.Listing;

namespace ForeverAtlas.Inventory.Restock.Backup;

/// <summary>A restock template as the backup file holds it, in the shape the workspace export has always written.</summary>
public record RestockTemplateBackup(Guid Id, string Name, string? Class, CharacterRole? Role, RestockTemplateTarget[] Items, DateTimeOffset SavedAt)
{
    internal static RestockTemplateBackup From(RestockTemplate template) =>
        new(template.Id.Value, template.Name, template.Class, template.Role, template.Items, template.SavedAt);
}
