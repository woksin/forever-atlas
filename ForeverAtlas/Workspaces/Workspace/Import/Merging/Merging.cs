using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Commands;
using Cratis.Types;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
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
using ForeverAtlas.Notifications.Delivery.GoalDeadline;
using ForeverAtlas.Notifications.Delivery.Preferences;
using ForeverAtlas.Settings.Accessibility.Preferences;
using ForeverAtlas.Today.Preferences.Setting;
using ForeverAtlas.Recap.TimeCapsules;
using ForeverAtlas.Recap.WeeklyReview.Reflection;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Workspaces.Workspace.Import.Merging;

/// <summary>
/// Merges sections of a workspace export file into an existing workspace (ADR 0161). The file is compared to the
/// workspace again, the chosen entries are appended together with a ledger entry, and nothing the workspace holds is
/// removed. A refused merge records nothing. The workspace index, the merge ledger, the three goal books, the four
/// workspace-wide settings a merge can replace (notification delivery, planning, accessibility, goal deadline lead),
/// the wanted list, the identity ledger, the restock template book (ADR 0191), the place note book (ADR 0209), the
/// PvP bonus week note (ADR 0214), the gear target list (ADR 0221), the event prep window book (ADR 0222), the farm
/// session backup index (ADR 0226), the guild points book (ADR 0254), the weekly reflection book (ADR 0301), and the time capsule book (ADR 0365)
/// are injected, so Chronicle guards the append against a change to any of them. Nested commands inject the projections
/// that guard talent and roster plans, profession specialization notes, watchlist entries and discovered backup sections.
/// Everything else the comparison reads is an advisory snapshot, and a merge only ever adds to it.
/// </summary>
/// <param name="WorkspaceId">The workspace the file is merged into.</param>
/// <param name="Content">The file's text. It is private and is not written to the audit trail.</param>
/// <param name="Choices">The choice per section. A section that is not named is skipped.</param>
[Command]
public record MergeWorkspaceExport(WorkspaceId WorkspaceId, [property: NotAudited] string Content, IEnumerable<WorkspaceMergeSectionChoice> Choices)
{
    [Unprotected("Characters, observations and add-only settings are advisory snapshot inputs for the comparison; the injected workspace, merge ledger, goal book, replaceable setting, wanted list, identity ledger, restock template book, consumable group book, place note book, gear target list, PvP bonus week note, event prep window, farm session backup index, player farm route book, guild points book, weekly reflection book, encounter prep note book, reputation turn-in book and time capsule book reads, plus projections injected by the nested merge checks, guard the append.")]
    public async Task<Result<MergePreparation, ValidationResult>> Provide(
        WorkspaceContents? contents, WorkspaceMergeLedger? ledger, GoalTree? tree, GoldGoalBook? goldGoals, CollectionGoalBook? collectionGoals,
        NotificationDeliveryPreferences? delivery, PlanningPreferences? planning, AccessibilityPreferences? accessibility, GoalDeadlineLead? deadlineLead,
        WantedList? wanted, CharacterIdentityLedger? identities, RestockTemplateBook? restockTemplates, PlaceNoteBook? places,
        PvpBonusWeekNote? bonusWeekNote, GearTargetList? gearTargets, PrepWindowBook? prepWindows, FarmSessionBackupIndex? farmSessions, SoftReserveBook? softReserves,
        IReadModels rm, TimeProvider clock,
        IOptions<JsonOptions> json, MarketProviderRegistry providers, IInstancesOf<IWorkspaceBackupSection> sections, CancellationToken cancellationToken,
        GuildPointsBook? guildPoints = null, PlayWindowAvailability? playWindows = null, WeeklyReflectionBook? reflections = null, AuthoredFarmRouteBook? farmRoutes = null,
        ConsumableGroupBook? consumableGroups = null,
        EncounterPrepBook? encounterNotes = null,
        AddonSetupVault? setupVault = null,
        TurnInRecipeBook? turnIns = null,
        TimeCapsuleBook? capsules = null)
    {
        if (contents is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace to merge the file into.", [nameof(WorkspaceId)]);

        var (merge, refusal) = await WorkspaceMerge.ReadAsync(
            WorkspaceId, Content, new(contents, ledger, tree, goldGoals, collectionGoals, delivery, planning, accessibility, deadlineLead, wanted, identities, restockTemplates, places, BonusWeekNote: bonusWeekNote,
                GearTargets: gearTargets, PrepWindows: prepWindows, FarmSessions: farmSessions, SoftReserves: softReserves, GuildPoints: guildPoints, PlayWindows: playWindows, Reflections: reflections, FarmRoutes: farmRoutes, ConsumableGroups: consumableGroups, EncounterNotes: encounterNotes, SetupVault: setupVault, TurnIns: turnIns, Capsules: capsules),
            new WorkspaceExportReader(rm, clock, json.Value.JsonSerializerOptions, sections), rm,
            json.Value.JsonSerializerOptions, providers, cancellationToken);
        if (merge is null) return ValidationResult.Error(refusal!, [nameof(Content)]);

        var choices = (Choices ?? []).ToDictionary(choice => choice.Section, choice => choice.Choice, StringComparer.Ordinal);

        if (merge.Plan(choices, providers, out refusal) is not { } plan)
            return ValidationResult.Error(refusal!, [nameof(Choices)]);
        return new MergePreparation(plan, merge, contents);
    }

    public async Task<Result<(WorkspaceMergeResult, IEnumerable<EventForEventSourceId>), ValidationResult>> Handle(
        MergePreparation preparation, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        var plan = preparation.Plan;
        var contents = preparation.Contents;
        Task<TDecision> Check<TDecision>(object command) => WorkspaceMergeChecks.Execute<TDecision>(pipeline, command, cancellationToken);
        // Admission follows the order of WorkspaceBackupLegacy, not the compare order. A section runs before the central watchlist check
        // when its Admission position is at or before 50, and the rest run last. The sections see the live value the preview read.
        var admissions = new Queue<IWorkspaceBackupSection>(preparation.Merge.Sections.Where(section => section.Position.Admission >= 0).OrderBy(section => section.Position.Admission));
        async Task<ValidationResult?> Admit(int through)
        {
            while (admissions.Count > 0 && admissions.Peek().Position.Admission <= through)
            {
                var section = admissions.Dequeue();
                if (await section.CheckMergeAdmission(WorkspaceId, plan.Events, contents, preparation.Merge.PreviewedLive(section.Name), pipeline, cancellationToken) is { } refusal)
                    return refusal with { Members = [nameof(Choices)] };
            }

            return null;
        }

        // The talent, roster and profession admissions belong to their sections and run at their own positions before the watchlist check.
        if (await Admit(40) is { } beforeWatchlist0) return beforeWatchlist0;
        if (await Admit(50) is { } beforeWatchlist) return beforeWatchlist;
        if (plan.Events.Any(entry => entry.Event is WatchlistGroupChanged or WatchlistItemOrganized))
        {
            var groupsId = WatchlistGroupsId.For(WorkspaceId);
            var groups = await Check<WatchlistGroupsMergeSnapshot>(new CaptureWatchlistGroupsMergeSnapshot(groupsId));
            if (!preparation.Merge.WatchGroupsMatch(groups.HasInstance ? new(groupsId, WorkspaceId, groups.Groups) : null))
                return ValidationResult.Error("Watchlist groups changed in the destination. Preview the merge again.", [nameof(Choices)]);
            foreach (var entry in plan.Events.Where(entry => entry.Event is WatchlistItemOrganized))
            {
                var check = await Check<WatchlistEntryMergeStatus>(new CheckWatchlistEntryMergeEligibility(new(Guid.Parse(entry.EventSourceId.Value))));
                if (check.Exists)
                    return ValidationResult.Error("The watchlist changed in the destination. Preview the merge again.", [nameof(Choices)]);
            }
        }
        if (await Admit(int.MaxValue) is { } last) return last;
        return (new WorkspaceMergeResult(plan.Sections, plan.Warnings, plan.NotMergedSections), plan.Events);
    }

    public sealed class MergePreparation
    {
        internal MergePreparation(WorkspaceMergePlan plan, WorkspaceMerge merge, WorkspaceContents contents) =>
            (Plan, Merge, Contents) = (plan, merge, contents);

        internal WorkspaceMergePlan Plan { get; }
        internal WorkspaceMerge Merge { get; }
        internal WorkspaceContents Contents { get; }
    }
}

// A pipeline refusal (including a protected read failure) is not a changed destination decision.
internal sealed class WorkspaceMergeCheckFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = context.Type == typeof(MergeWorkspaceExport) && exception is WorkspaceMergeCheckFailed failure
            ? failure.Result
            : null;
        return result is not null;
    }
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
            .WithMessage("Choose what to do with each section of the file.")
            .Must(choices => choices is not null && choices.DistinctBy(choice => choice.Section, StringComparer.Ordinal).Count() == choices.Count())
            .WithMessage("A section was given two choices. Nothing was merged.");
    }
}

/// <summary>What the merge recorded.</summary>
/// <param name="Sections">The sections that recorded something, with the choice made, the entries written and the entries left out.</param>
/// <param name="Warnings">Why entries were left out.</param>
/// <param name="NotMergedSections">Sections the file holds that a merge does not take in this version; nothing of them was recorded.</param>
public record WorkspaceMergeResult(
    IEnumerable<WorkspaceMergedSection> Sections, IEnumerable<WorkspaceImportWarning> Warnings, IEnumerable<string> NotMergedSections);
