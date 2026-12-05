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
            var restored = 0;
            foreach (var template in templates)
            {
                if (template is null || !seen.Add(template.Id)) return $"A restock template {Invalid}";
                var save = new SaveRestockTemplate(workspace, new(template.Id), template.Name, template.Class, template.Role, template.Items);
                if (!validator.Validate(save).IsValid) return $"A restock template {Invalid}";
                if (template.Items.Any(item => !_itemInfo.ContainsKey(ItemInfoId.For(workspace, item.ItemId).Value)))
                {
                    // A file always holds the catalog entries its templates name. A merge may leave the catalog out, and
                    // then the whole template is left out: none is saved in part or with an unobserved item (ADR 0191).
                    if (seed is null) return $"A restock template {Invalid}";
                    Warn(WorkspaceImportWarnings.RestockTemplateItemNotInCatalog);
                    continue;
                }

                Events.Add(new(workspace, save.ToEvent()) { Occurred = template.SavedAt });
                restored++;
            }
            Sections.Add(new(WorkspaceImportSections.RestockTemplates, restored, templates.Length - restored));
            return null;
        }
    }
}
