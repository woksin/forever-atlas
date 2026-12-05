using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Notifications.Delivery.GoalDeadline;
using ForeverAtlas.Notifications.Delivery.Preferences;
using ForeverAtlas.Settings.Accessibility.Preferences;
using ForeverAtlas.Today.Preferences.Setting;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Workspaces.Workspace.Import.MergePreviewing;

/// <summary>
/// Shows how a workspace export file compares to an existing workspace, section by section, without recording
/// anything (ADR 0161).
/// </summary>
/// <param name="WorkspaceId">The workspace the file would be merged into.</param>
/// <param name="Content">The file's text. It is private and is not written to the audit trail.</param>
[Command]
public record PreviewWorkspaceMerge(WorkspaceId WorkspaceId, [property: NotAudited] string Content)
{
    [Unprotected("Preview is advisory and appends no events; the merge compares the file to the workspace again.")]
    public async Task<Result<WorkspaceMergePreview, ValidationResult>> Provide(
        WorkspaceContents? contents, WorkspaceMergeLedger? ledger, GoalTree? tree, GoldGoalBook? goldGoals, CollectionGoalBook? collectionGoals,
        NotificationDeliveryPreferences? delivery, PlanningPreferences? planning, AccessibilityPreferences? accessibility, GoalDeadlineLead? deadlineLead,
        WantedList? wanted, CharacterIdentityLedger? identities, RestockTemplateBook? restockTemplates,
        ForeverAtlasDbContext db, IReadModels rm, TimeProvider clock,
        IOptions<JsonOptions> json, MarketProviderRegistry providers, CancellationToken cancellationToken)
    {
        var (merge, refusal) = await WorkspaceMerge.ReadAsync(
            WorkspaceId, Content, new(contents, ledger, tree, goldGoals, collectionGoals, delivery, planning, accessibility, deadlineLead, wanted, identities, restockTemplates),
            new WorkspaceExportReader(db, rm, clock),
            json.Value.JsonSerializerOptions, providers, cancellationToken);
        if (merge is null) return ValidationResult.Error(refusal!, [nameof(Content)]);

        // What the suggested choices would leave out. Other choices can leave out more or less; the merge reports its own.
        return new WorkspaceMergePreview(merge.Sections, [.. merge.Warnings, .. merge.LeftOut(merge.SuggestedChoices(), providers)], merge.UnknownSections,
            merge.NotMergedSections);
    }

    public WorkspaceMergePreview Handle(WorkspaceMergePreview preview) => preview;
}

public class PreviewWorkspaceMergeValidator : CommandValidator<PreviewWorkspaceMerge>
{
    public PreviewWorkspaceMergeValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull();
        RuleFor(command => command.Content).NotEmpty().MaximumLength(WorkspaceImportFile.MaxBytes);
    }
}

/// <summary>How the file compares to the workspace.</summary>
/// <param name="Sections">The comparison per section the file holds.</param>
/// <param name="Warnings">Why a section is blocked, and what the suggested choices would leave out.</param>
/// <param name="UnknownSections">Sections of the file this version does not handle; they are not merged.</param>
/// <param name="NotMergedSections">Sections the file holds that a new-workspace import restores and a merge does not take in this version.</param>
public record WorkspaceMergePreview(
    IEnumerable<WorkspaceMergeSection> Sections,
    IEnumerable<WorkspaceImportWarning> Warnings,
    IEnumerable<string> UnknownSections,
    IEnumerable<string> NotMergedSections);
