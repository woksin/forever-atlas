using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Inventory.Restock.Templates.Saving;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddRestockTemplates()
        {
            if (export.RestockTemplates is not { Length: > 0 } templates) return null;
            if (templates.Length > RestockTemplateBook.MaximumTemplates) return $"The restock templates section {Invalid}";

            var seen = new HashSet<Guid>();
            var validator = new SaveRestockTemplateValidator();
            foreach (var template in templates)
            {
                if (template is null || !seen.Add(template.Id)) return $"A restock template {Invalid}";
                var save = new SaveRestockTemplate(workspace, new(template.Id), template.Name, template.Class, template.Role, template.Items);
                if (!validator.Validate(save).IsValid || template.Items.Any(item => !_itemInfo.ContainsKey(ItemInfoId.For(workspace, item.ItemId).Value)))
                    return $"A restock template {Invalid}";

                Events.Add(new(workspace, save.ToEvent()) { Occurred = template.SavedAt });
            }
            Sections.Add(new(WorkspaceImportSections.RestockTemplates, templates.Length, 0));
            return null;
        }
    }
}
