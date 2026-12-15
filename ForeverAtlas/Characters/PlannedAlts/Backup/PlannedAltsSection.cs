using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.PlannedAlts.Linking;
using ForeverAtlas.Characters.PlannedAlts.Planning;
using ForeverAtlas.Characters.PlannedAlts.Shelf;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Characters.PlannedAlts.Backup;

/// <summary>The planned-alt shelf carried by private workspace exports and backups.</summary>
[Scoped]
public sealed class PlannedAltsSection(IReadModels models) : IWorkspaceBackupSection
{
    public string Name => "plannedAlts";

    public int MaximumEntries => WorkspaceImportLimits.MaxCharacters;

    public IReadOnlyList<string> DependsOn => ["characterIdentities", "characterIdentityDecisions"];

    // Restore after identity decisions, including archived characters and linked aliases. Selective merge does not take this shelf.
    public WorkspaceBackupPosition Position => new(Restore: 580, Compare: -1, NotMerged: 50);

    public IReadOnlyList<BackupMergeGroup> MergeGroups => [];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        if (context.Audience == BackupAudience.MergeSnapshot) return null;
        var book = await models.GetInstanceById<PlannedAltBook>(context.Workspace.Value).WaitAsync(cancellationToken);
        if (book is not { Entries.Length: > 0 }) return null;

        var entries = book.Entries.Select(plan => plan.CharacterId is { } character && !context.SelectedCharacterIds.Contains(character.Value)
            ? plan with { CharacterId = null }
            : plan).ToArray();
        return JsonSerializer.SerializeToElement(entries, context.Json);
    }

    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<PlannedAltEntry[]>(json);

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<PlannedAltEntry>());

    Task<ValidationResult?> IWorkspaceBackupSection.CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context) => context.IsMerge
        ? new([], 0, string.Empty) { Summaries = [] }
        : RestorePlans(value.Deserialize<PlannedAltEntry[]>(context.Json) ?? [], context);

    BackupSectionPlan RestorePlans(PlannedAltEntry[] plans, BackupRestoreContext context)
    {
        var ids = new HashSet<PlannedAltId>();
        var linkedCharacters = new HashSet<Guid>();
        var events = new List<EventForEventSourceId>();
        var unresolvedLinks = 0;
        foreach (var plan in plans)
        {
            if (plan is null || !AcceptPlan(plan, ids))
                return Refused("The file contains invalid or duplicate alt plans.");

            events.Add(new(context.Workspace, new AltPlanned(context.Workspace, plan.Id, plan.Intent)));
            if (plan.CharacterId is null) continue;
            if (plan.CharacterId.Value == Guid.Empty || context.Entered(plan.CharacterId.Value) is not { } character)
            {
                // Keep the plan without its link rather than refusing the whole import.
                unresolvedLinks++;
                continue;
            }

            // Preserve the alias rather than routing the link to the kept character, so it still appears stale.
            if (!linkedCharacters.Add(character.Value))
                return Refused("The file contains duplicate alt plan links.");

            events.Add(new(context.Workspace, new PlannedAltLinkedToCharacter(context.Workspace, plan.Id, character)));
        }

        return context.CheckEventBudget(events.Count) is { } refusal
            ? Refused(refusal)
            : new(events, 0, string.Empty) { Summaries = [new(Name, plans.Length, unresolvedLinks)] };
    }

    static bool AcceptPlan(PlannedAltEntry plan, HashSet<PlannedAltId> ids) =>
        plan.Id is { Value: var id } && id != Guid.Empty && ids.Add(plan.Id) && AltPlanRules.ValidIntent(plan.Intent);

    static BackupSectionPlan Refused(string refusal) => new([], 0, string.Empty) { Refusal = refusal };
}
