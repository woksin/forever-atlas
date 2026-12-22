using Cratis.Types;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Agenda.EventPrep.Listing;
using ForeverAtlas.Agenda.GuildPoints.Listing;
using ForeverAtlas.Agenda.SoftReserves.Listing;
using ForeverAtlas.Progression.EncounterPrep.Listing;
using ForeverAtlas.Progression.Reputation.TurnIns.Planning;
using ForeverAtlas.Agenda.PlayWindows.Setting;
using ForeverAtlas.Agenda.Pvp.NoteSetting;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Notifications.Delivery.GoalDeadline;
using ForeverAtlas.Notifications.Delivery.Preferences;
using ForeverAtlas.Settings.Accessibility.Preferences;
using ForeverAtlas.Today.Preferences.Setting;
using ForeverAtlas.Recap.TimeCapsules;
using ForeverAtlas.Recap.WeeklyReview.Reflection;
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
/// <param name="Choices">The choices to preview. Without them the suggested choices are previewed.</param>
[Command]
public record PreviewWorkspaceMerge(
    WorkspaceId WorkspaceId, [property: NotAudited] string Content, IEnumerable<WorkspaceMergeSectionChoice>? Choices = null)
{
    [Unprotected("Preview is advisory and appends no events; the merge compares the file to the workspace again.")]
    public async Task<Result<WorkspaceMergePreview, ValidationResult>> Provide(
        WorkspaceContents? contents, WorkspaceMergeLedger? ledger, GoalTree? tree, GoldGoalBook? goldGoals, CollectionGoalBook? collectionGoals,
        NotificationDeliveryPreferences? delivery, PlanningPreferences? planning, AccessibilityPreferences? accessibility, GoalDeadlineLead? deadlineLead,
        WantedList? wanted, CharacterIdentityLedger? identities, RestockTemplateBook? restockTemplates, PlaceNoteBook? places,
        PvpBonusWeekNote? bonusWeekNote, GearTargetList? gearTargets, PrepWindowBook? prepWindows, FarmSessionBackupIndex? farmSessions, SoftReserveBook? softReserves,
        IReadModels rm, TimeProvider clock,
        IOptions<JsonOptions> json, MarketProviderRegistry providers, IInstancesOf<IWorkspaceBackupSection> sections, CancellationToken cancellationToken, GuildPointsBook? guildPoints = null,
        PlayWindowAvailability? playWindows = null, WeeklyReflectionBook? reflections = null, AuthoredFarmRouteBook? farmRoutes = null,
        ConsumableGroupBook? consumableGroups = null,
        EncounterPrepBook? encounterNotes = null,
        AddonSetupVault? setupVault = null,
        TurnInRecipeBook? turnIns = null,
        TimeCapsuleBook? capsules = null)
    {
        var (merge, refusal) = await WorkspaceMerge.ReadAsync(
            WorkspaceId, Content, new(contents, ledger, tree, goldGoals, collectionGoals, delivery, planning, accessibility, deadlineLead, wanted, identities, restockTemplates, places, BonusWeekNote: bonusWeekNote,
                GearTargets: gearTargets, PrepWindows: prepWindows, FarmSessions: farmSessions, SoftReserves: softReserves, GuildPoints: guildPoints, PlayWindows: playWindows, Reflections: reflections, FarmRoutes: farmRoutes, ConsumableGroups: consumableGroups, EncounterNotes: encounterNotes, SetupVault: setupVault, TurnIns: turnIns, Capsules: capsules),
            new WorkspaceExportReader(rm, clock, json.Value.JsonSerializerOptions, sections), rm,
            json.Value.JsonSerializerOptions, providers, cancellationToken);
        if (merge is null) return ValidationResult.Error(refusal!, [nameof(Content)]);

        // The suggested choices when none are given. The screen asks again when the player changes a choice, so the
        // counts always describe what a merge with the shown choices records (ADR 0191), including the warning when
        // imported opportunity plans would be restored stale and would not claim stock or gold (ADR 0239).
        Dictionary<string, WorkspaceMergeChoice>? choices = null;
        if (Choices is not null)
        {
            choices = new(StringComparer.Ordinal);
            foreach (var choice in Choices.Where(choice => choice?.Section is not null)) choices[choice!.Section] = choice.Choice;
        }

        var reading = merge.Read(choices, providers);
        return new WorkspaceMergePreview(reading.Sections, reading.Warnings, merge.UnknownSections, merge.NotMergedSections, reading.Refusal);
    }

    public WorkspaceMergePreview Handle(WorkspaceMergePreview preview) => preview;
}

public class PreviewWorkspaceMergeValidator : CommandValidator<PreviewWorkspaceMerge>
{
    public PreviewWorkspaceMergeValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull();
        RuleFor(command => command.Content).NotEmpty().MaximumLength(WorkspaceImportFile.MaxBytes);
        RuleFor(command => command.Choices).Must(choices => choices is null || choices.Count() <= Merging.MergeWorkspaceExportValidator.MaxChoices);
    }
}

/// <summary>How the file compares to the workspace.</summary>
/// <param name="Sections">The comparison per section the file holds.</param>
/// <param name="Warnings">Why a section is blocked, and what the previewed choices would leave out.</param>
/// <param name="UnknownSections">Sections of the file this version does not handle; they are not merged.</param>
/// <param name="NotMergedSections">Sections the file holds that a new-workspace import restores and a merge does not take in this version.</param>
/// <param name="Refusal">Why a merge with the previewed choices would be refused as a whole, when it would.</param>
public record WorkspaceMergePreview(
    IEnumerable<WorkspaceMergeSection> Sections,
    IEnumerable<WorkspaceImportWarning> Warnings,
    IEnumerable<string> UnknownSections,
    IEnumerable<string> NotMergedSections,
    string? Refusal = null);
