using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Inventory.MailRouting.Backup;

/// <summary>A mail routing rule as the backup file holds it. A copy of the central export row.</summary>
internal sealed record MailRoutingRuleBackup(
    Guid Id,
    string Name,
    MailRoutingMatch Match,
    int[] ItemIds,
    Guid? PlanId,
    Guid DestinationId,
    int KeepOnSource,
    int Priority,
    DateTimeOffset DefinedAt)
{
    internal static MailRoutingRuleBackup From(MailRoutingRule rule) => new(
        rule.Id.Value, rule.Name, rule.Match, rule.ItemIds, rule.PlanId?.Value, rule.DestinationId.Value,
        rule.KeepOnSource, rule.Priority, rule.DefinedAt);
}

/// <summary>The mail routing rules the player entered. Rules that need a saved plan, or whose destination is not in the file, are left out with a warning.</summary>
[Scoped]
public sealed class MailRoutingRulesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.MailRoutingRules;

    public int MaximumEntries => MailRoutingLimits.MaxRulesPerWorkspace;

    // Saved-plan rules are always skipped, so no production plan state is read and no ordering is owed to that section.
    public IReadOnlyList<string> DependsOn => [];

    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new([Name], MailRoutingLimits.MaxRulesPerWorkspace, WorkspaceBackupLegacy.CapOrder("mailRoutingRules")),
        new([Name, "*", "itemIds"], MailRoutingLimits.MaxItemsPerRule, WorkspaceBackupLegacy.CapOrder("mailRoutingRules", "*", "itemIds"))
    ];

    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, MailRoutingLimits.MaxRulesPerWorkspace)];

    // No raw shape or typed check existed: a malformed value is the unreadable-file refusal of the binding.
    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        // Only the rules the player entered; the mail plan is derived again from them and the observed inventory.
        var rules = (await models.Current<MailRoutingRule>(rule => rule.WorkspaceId == context.Workspace).WaitAsync(cancellationToken))
            .OrderBy(rule => rule.DefinedAt).ThenBy(rule => rule.Id.Value).Select(MailRoutingRuleBackup.From).ToArray();
        return rules.Length == 0 ? null : JsonSerializer.SerializeToElement(rules, context.Json);
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [.. (Read(value, side.Json) ?? []).Select(rule => new BackupEntry(null,
        Normalised(rule.Name),
        Text(rule.Name.Trim(), rule.Match, rule.ItemIds.Order().ToArray(), rule.PlanId, side.Who(rule.DestinationId), rule.KeepOnSource, rule.Priority),
        JsonSerializer.SerializeToElement(rule, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var rules = Read(value, context.Json) ?? [];
        if (rules.Length > MailRoutingLimits.MaxRulesPerWorkspace) return Refused($"The mail routing rules section {Invalid}");
        var workspace = context.Workspace;
        var events = new List<EventForEventSourceId>();
        int restored = 0, skipped = 0, needsPlan = 0, noDestination = 0;
        var validator = new DefineMailRoutingRuleValidator();
        var seen = new HashSet<Guid>();
        foreach (var rule in rules)
        {
            if (rule is null || rule.Id == Guid.Empty || !seen.Add(rule.Id)) return Refused($"A mail routing rule {Invalid}");
            var destination = context.Character(rule.DestinationId);
            var define = new DefineMailRoutingRule(workspace, rule.Name, rule.Match, rule.ItemIds?.Select(id => new ItemKey(id)).ToArray(),
                rule.PlanId is { } planId ? new Workshop.Production.PlanId(planId) : null, destination ?? CharacterId.New(),
                new(rule.KeepOnSource), new(rule.Priority));
            if (rule.DestinationId == Guid.Empty || !validator.Validate(define).IsValid)
                return Refused($"The mail routing rule \"{Shown(rule.Name)}\" {Invalid}");
            if (rule.Match == MailRoutingMatch.SavedPlanInputs || destination is null)
            {
                skipped++;
                if (rule.Match == MailRoutingMatch.SavedPlanInputs) needsPlan++;
                else noDestination++;
                continue;
            }

            MailRoutingRuleId id = ObservationIdentifier.For("imported-mail-routing-rule", workspace, context.Old(rule.Id));
            events.AddRange(define.Handle(new(MailRoutingLimits.MaxRulesPerWorkspace - restored), id).Item2.Select(@event => At(@event, rule.DefinedAt)));
            restored++;
        }

        var warnings = new Dictionary<string, int>();
        if (needsPlan > 0) warnings[WorkspaceImportWarnings.MailRuleNeedsSavedPlan] = needsPlan;
        if (noDestination > 0) warnings[WorkspaceImportWarnings.MailDestinationNotFound] = noDestination;
        return new(events, 0, string.Empty)
        {
            Warnings = warnings,
            Summaries = restored + skipped > 0 ? [new(Name, restored, skipped)] : []
        };
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    static BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text };

    // Entered text keeps the time it was entered, as the read models show it.
    static EventForEventSourceId At(EventForEventSourceId @event, DateTimeOffset occurred) =>
        new(@event.EventSourceId, @event.Event) { Occurred = occurred };

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);

    // Refusals quote the file; keep the quote short and on one line.
    static string Shown(string? text) =>
        string.Concat((text ?? string.Empty).Where(character => !char.IsControl(character)).Take(60));

    // Names are the same when they read the same: case and spacing do not make a second entry.
    static string Normalised(string? name) =>
        string.Join(' ', (name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    // The file's reader binds names without regard to case.
    static MailRoutingRuleBackup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<MailRoutingRuleBackup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });
}
