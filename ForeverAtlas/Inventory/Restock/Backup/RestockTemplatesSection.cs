using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Inventory.Restock.Templates.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Inventory.Restock.Backup;

/// <summary>
/// The class and role restock templates the player saved. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportRestockTemplates.AddRestockTemplates</c>, the <c>RestockTemplates</c> row of <c>WorkspaceMerge</c> and
/// <c>Exporting.RestockTemplateLimits</c>).
/// </summary>
[Scoped]
public sealed class RestockTemplatesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => "restockTemplates";

    public int MaximumEntries => RestockTemplateBook.MaximumTemplates;

    // The legacy step read no characters; it needed the catalog the accounts carry.
    public IReadOnlyList<string> DependsOn => ["accountExports"];

    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new(["restockTemplates"], RestockTemplateBook.MaximumTemplates, WorkspaceBackupLegacy.CapOrder("restockTemplates")),
        new(["restockTemplates", "*", "items"], RestockTemplateBook.MaximumItemsPerTemplate, WorkspaceBackupLegacy.CapOrder("restockTemplates", "*", "items"))
    ];

    // The export names the section when there are too many templates and the items section when one template holds too many.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    public IEnumerable<ExportOverLimit> OverLimits(JsonElement? captured, BackupCaptureContext context)
    {
        var templates = captured is { } value ? value.Deserialize<RestockTemplateBackup[]>(context.Json) ?? [] : [];
        if (templates.Length > RestockTemplateBook.MaximumTemplates)
            yield return new(WorkspaceImportSections.RestockTemplates, templates.Length, RestockTemplateBook.MaximumTemplates);
        var largest = templates.Max(template => (int?)template.Items.Length) ?? 0;
        if (largest > RestockTemplateBook.MaximumItemsPerTemplate)
            yield return new(WorkspaceImportSections.RestockTemplateItems, largest, RestockTemplateBook.MaximumItemsPerTemplate);
    }

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var templates = (await RestockTemplateBook.Load(context.Workspace, models).WaitAsync(cancellationToken)).OrderBy(template => template.Id.Value).ToArray();
        return templates.Length == 0 ? null : JsonSerializer.SerializeToElement(templates.Select(RestockTemplateBackup.From).ToArray(), context.Json);
    }

    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<RestockTemplateBackup[]>(json);

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The destination as the protected read of the command holds it; no templates is an absent value.
    public BackupGuarded? Guarded(BackupGuardedReads reads, JsonSerializerOptions json) =>
        new(reads.Get<RestockTemplateBook>()?.Templates is { Length: > 0 } templates
            ? JsonSerializer.SerializeToElement(templates.OrderBy(template => template.Id.Value).Select(RestockTemplateBackup.From).ToArray(), json)
            : null);

    // A template keeps the id the file gives it: the same id is the same template, and a differing one can take the file's version.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.GuardedSettings, RestockTemplateBook.MaximumTemplates) { Placement = BackupRowPlacement.Keyed }];

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (value.Deserialize<RestockTemplateBackup[]>(side.Json) ?? []).Where(template => template is not null).Select(template => new BackupEntry(
            null, template.Id.ToString("N"),
            Text(template.Name.Trim(), Clean(template.Class), template.Role,
                template.Items.OrderBy(item => item.ItemId).Select(item => Text(item.ItemId, item.TargetQuantity, Clean(item.Note))).ToArray()),
            JsonSerializer.SerializeToElement(template, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var workspace = context.Workspace;
        var code = WorkspaceImportWarnings.RestockTemplateItemNotInCatalog;
        BackupSectionPlan Refused(string text) => new([], 0, code) { Refusal = text, Summaries = [] };

        // An absent or empty section records nothing and has no row.
        if (value.Deserialize<RestockTemplateBackup[]>(context.Json) is not { Length: > 0 } templates) return new([], 0, code) { Summaries = [] };
        if (templates.Length > RestockTemplateBook.MaximumTemplates) return Refused($"The restock templates section {Invalid}");

        var events = new List<EventForEventSourceId>();
        var seen = new HashSet<Guid>();
        var validator = new SaveRestockTemplateValidator();
        foreach (var template in templates)
        {
            if (template is null || !seen.Add(template.Id)) return Refused($"A restock template {Invalid}");
            var save = new SaveRestockTemplate(workspace, new(template.Id), template.Name,
                template.Class is { } className ? new(className) : null, template.Role, template.Items);
            if (!validator.Validate(save).IsValid) return Refused($"A restock template {Invalid}");
            if (template.Items.Any(item => !context.ItemInfo(item.ItemId)))
            {
                // A file always holds the catalog entries its templates name. A merge may leave the catalog out, and
                // then the whole template is left out: none is saved in part or with an unobserved item (ADR 0191).
                if (!context.IsMerge) return Refused($"A restock template {Invalid}");
                continue;
            }

            events.Add(new(workspace, save.ToEvent()) { Occurred = template.SavedAt });
        }

        // The row is (restored, left out); each template left out is one warning.
        return new(events, templates.Length - events.Count, code);
    }

    static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);
}
