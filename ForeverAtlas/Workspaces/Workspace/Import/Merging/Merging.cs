using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.EventPrep.Listing;
using ForeverAtlas.Agenda.GuildPoints.Listing;
using ForeverAtlas.Agenda.SoftReserves.Listing;
using ForeverAtlas.Progression.EncounterPrep.Listing;
using ForeverAtlas.Progression.Reputation.TurnIns.Planning;
using ForeverAtlas.Agenda.PlayWindows.Setting;
using ForeverAtlas.Agenda.Pvp.NoteSetting;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.RosterPlan.Plans;
using ForeverAtlas.Characters.RosterPlan.Setting;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Characters.Talents.SavingBuild;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Market.Watchlist.OrganizingItem;
using ForeverAtlas.Market.Watchlist.SettingGroup;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Professions.Specializations.Recording;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Notifications.Delivery.GoalDeadline;
using ForeverAtlas.Notifications.Delivery.Preferences;
using ForeverAtlas.Settings.Accessibility.Preferences;
using ForeverAtlas.Today.Preferences.Setting;
using ForeverAtlas.Recap.WeeklyReview.Reflection;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;

namespace ForeverAtlas.Workspaces.Workspace.Import.Merging;

/// <summary>
/// Merges sections of a workspace export file into an existing workspace (ADR 0161). The file is compared to the
/// workspace again, the chosen entries are appended together with a ledger entry, and nothing the workspace holds is
/// removed. A refused merge records nothing. The workspace index, the merge ledger, the three goal books, the four
/// workspace-wide settings a merge can replace (notification delivery, planning, accessibility, goal deadline lead),
/// the wanted list, the identity ledger, the restock template book (ADR 0191), the place note book (ADR 0209), the
/// PvP bonus week note (ADR 0214), the gear target list (ADR 0221), the event prep window book (ADR 0222), the farm
/// session backup index (ADR 0226), the guild points book (ADR 0254), and the weekly reflection book (ADR 0301)
/// are injected, so Chronicle guards the append against a change to any of them. Decision reads do the same for
/// characters receiving talent or roster plans (ADRs 0304 and 0318) or profession specialization notes (ADR 0326).
/// Everything else the comparison reads is an advisory snapshot, and a merge only ever adds to it.
/// </summary>
/// <param name="WorkspaceId">The workspace the file is merged into.</param>
/// <param name="Content">The file's text. It is private and is not written to the audit trail.</param>
/// <param name="Choices">The choice per section. A section that is not named is skipped.</param>
[Command]
public record MergeWorkspaceExport(WorkspaceId WorkspaceId, [property: NotAudited] string Content, IEnumerable<WorkspaceMergeSectionChoice> Choices)
{
    [Unprotected("Characters, observations and add-only settings are advisory snapshot inputs for the comparison; the injected workspace, merge ledger, goal book, replaceable setting, wanted list, identity ledger, restock template book, consumable group book, place note book, gear target list, PvP bonus week note, event prep window, farm session backup index, player farm route book, guild points book, weekly reflection book, encounter prep note book and reputation turn-in book reads, plus decision reads of destination talent and roster plans and specialization notes, guard the append.")]
    public async Task<Result<WorkspaceMergePlan, ValidationResult>> Provide(
        WorkspaceContents? contents, WorkspaceMergeLedger? ledger, GoalTree? tree, GoldGoalBook? goldGoals, CollectionGoalBook? collectionGoals,
        NotificationDeliveryPreferences? delivery, PlanningPreferences? planning, AccessibilityPreferences? accessibility, GoalDeadlineLead? deadlineLead,
        WantedList? wanted, CharacterIdentityLedger? identities, RestockTemplateBook? restockTemplates, PlaceNoteBook? places,
        PvpBonusWeekNote? bonusWeekNote, GearTargetList? gearTargets, PrepWindowBook? prepWindows, FarmSessionBackupIndex? farmSessions, SoftReserveBook? softReserves,
        ForeverAtlasDbContext db, IReadModels rm, TimeProvider clock,
        IOptions<JsonOptions> json, MarketProviderRegistry providers, CancellationToken cancellationToken, IDecisionReads reads,
        GuildPointsBook? guildPoints = null, PlayWindowAvailability? playWindows = null, WeeklyReflectionBook? reflections = null, AuthoredFarmRouteBook? farmRoutes = null,
        ConsumableGroupBook? consumableGroups = null,
        EncounterPrepBook? encounterNotes = null,
        AddonSetupVault? setupVault = null,
        TurnInRecipeBook? turnIns = null)
    {
        if (contents is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace to merge the file into.", [nameof(WorkspaceId)]);

        var (merge, refusal) = await WorkspaceMerge.ReadAsync(
            WorkspaceId, Content, new(contents, ledger, tree, goldGoals, collectionGoals, delivery, planning, accessibility, deadlineLead, wanted, identities, restockTemplates, places, BonusWeekNote: bonusWeekNote,
                GearTargets: gearTargets, PrepWindows: prepWindows, FarmSessions: farmSessions, SoftReserves: softReserves, GuildPoints: guildPoints, PlayWindows: playWindows, Reflections: reflections, FarmRoutes: farmRoutes, ConsumableGroups: consumableGroups, EncounterNotes: encounterNotes, SetupVault: setupVault, TurnIns: turnIns),
            new WorkspaceExportReader(db, rm, clock), rm,
            json.Value.JsonSerializerOptions, providers, cancellationToken);
        if (merge is null) return ValidationResult.Error(refusal!, [nameof(Content)]);

        var choices = new Dictionary<string, WorkspaceMergeChoice>(StringComparer.Ordinal);
        foreach (var choice in Choices ?? [])
        {
            if (!choices.TryAdd(choice.Section, choice.Choice))
                return ValidationResult.Error("A section was given two choices. Nothing was merged.", [nameof(Choices)]);
        }

        if (merge.Plan(choices, providers, out refusal) is not { } plan)
            return ValidationResult.Error(refusal!, [nameof(Choices)]);

        // A character's plan set merges as a unit, only into an empty destination. Guard that decision against
        // concurrent edits, including a target being set after the preview/export read.
        foreach (var source in plan.Events.Where(entry => entry.Event is TalentBuildSaved).Select(entry => entry.EventSourceId.Value).Distinct())
        {
            if ((await reads.Get<CharacterTalentPlans>(Guid.Parse(source))).Instance is { Builds.Length: > 0 })
                return ValidationResult.Error("Talent plans changed in the destination. Preview the merge again.", [nameof(Choices)]);
        }
        if (await CheckLevelingTargets(plan, contents, reads) is { } targetRefusal)
            return ValidationResult.Error(targetRefusal, [nameof(Choices)]);
        foreach (var entry in plan.Events.Where(entry => entry.Event is RosterPlanSet))
        {
            if ((await reads.Get<CharacterRosterPlan>(Guid.Parse(entry.EventSourceId.Value))).Instance is { } existing && !existing.Plan.IsEmpty)
                return ValidationResult.Error("Roster plans changed in the destination. Preview the merge again.", [nameof(Choices)]);
        }
        foreach (var source in plan.Events.Where(entry => entry.Event is ProfessionSpecializationRecorded).Select(entry => entry.EventSourceId.Value).Distinct())
        {
            var id = Guid.Parse(source);
            var characterId = new CharacterId(id);
            var character = (await reads.Get<CharacterDetail>(id)).Instance;
            var alreadyIndexed = WorkspaceContents.OwnsCharacter(contents, characterId);
            if (((alreadyIndexed || character is not null) && !CharacterSpecializations.IsActive(WorkspaceId, characterId, character, contents)) ||
                (await reads.Get<CharacterSpecializations>(id)).Instance is { Entries.Length: > 0 })
                return ValidationResult.Error("The destination for profession specialization notes changed. Preview the merge again.", [nameof(Choices)]);
        }
        if (plan.Events.Any(entry => entry.Event is WatchlistGroupChanged or WatchlistItemOrganized))
        {
            var groups = (await reads.Get<WatchlistGroups>(WatchlistGroupsId.For(WorkspaceId).Value)).Instance;
            if (!merge.WatchGroupsMatch(groups))
                return ValidationResult.Error("Watchlist groups changed in the destination. Preview the merge again.", [nameof(Choices)]);
            foreach (var entry in plan.Events.Where(entry => entry.Event is WatchlistItemOrganized))
            {
                if ((await reads.Get<WatchlistEntry>(Guid.Parse(entry.EventSourceId.Value))).Instance is not null)
                    return ValidationResult.Error("The watchlist changed in the destination. Preview the merge again.", [nameof(Choices)]);
            }
        }
        return plan;
    }

    async Task<string?> CheckLevelingTargets(WorkspaceMergePlan plan, WorkspaceContents contents, IDecisionReads reads)
    {
        var owners = plan.Events.Select(entry => entry.Event).OfType<LevelingTargetSet>().Select(entry => entry.Target.CharacterId).ToArray();
        if (owners.Length == 0) return null;
        var current = (await reads.Get<LevelingTargetBook>(WorkspaceId.Value)).Instance;
        if ((current?.Entries.Length ?? 0) + owners.Length > LevelingTarget.MaximumTargets ||
            owners.Any(owner => current?.Find(owner) is not null))
            return "Leveling targets changed in the destination. Preview the merge again.";
        foreach (var owner in owners.Where(owner => WorkspaceContents.OwnsCharacter(contents, owner)))
        {
            var character = (await reads.Get<CharacterDetail>(owner.Value)).Instance;
            if (character is not { RetiredAt: null } || character.WorkspaceId != WorkspaceId)
                return "A leveling target character changed in the destination. Preview the merge again.";
        }
        return null;
    }

    public (WorkspaceMergeResult, IEnumerable<EventForEventSourceId>) Handle(WorkspaceMergePlan plan) =>
        (new(plan.Sections, plan.Warnings, plan.NotMergedSections), plan.Events);
}

public class MergeWorkspaceExportValidator : CommandValidator<MergeWorkspaceExport>
{
    /// <summary>More choices than there are sections is not something the screen sends.</summary>
    public const int MaxChoices = 64;

    public MergeWorkspaceExportValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull();
        RuleFor(command => command.Content).NotEmpty().MaximumLength(WorkspaceImportFile.MaxBytes);
        RuleFor(command => command.Choices).NotNull()
            .Must(choices => choices is not null && choices.Take(MaxChoices + 1).Count() <= MaxChoices &&
                choices.All(choice => choice is { Section.Length: > 0 and <= 64 } && Enum.IsDefined(choice.Choice)))
            .WithMessage("Choose what to do with each section of the file.");
    }
}

/// <summary>What the merge recorded.</summary>
/// <param name="Sections">The sections that recorded something, with the choice made, the entries written and the entries left out.</param>
/// <param name="Warnings">Why entries were left out.</param>
/// <param name="NotMergedSections">Sections the file holds that a merge does not take in this version; nothing of them was recorded.</param>
public record WorkspaceMergeResult(
    IEnumerable<WorkspaceMergedSection> Sections, IEnumerable<WorkspaceImportWarning> Warnings, IEnumerable<string> NotMergedSections);
