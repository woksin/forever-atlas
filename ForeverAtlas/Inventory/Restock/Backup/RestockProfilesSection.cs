using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Inventory.Restock.Backup;

/// <summary>
/// The restock targets the player set for each character. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportPlan.AddRestockProfiles</c> and <c>WorkspaceMerge.CompareEntries</c> restock profiles row).
/// </summary>
[Scoped]
public sealed class RestockProfilesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => "restockProfiles";

    // Legacy: one profile per character, so the characters of the file bound the section.
    public int MaximumEntries => WorkspaceImportLimits.MaxCharacters;

    // Characters are resolved through the identity rows with the raw resolver, as the legacy step did.
    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new(["restockProfiles"], WorkspaceImportLimits.MaxCharacters, WorkspaceBackupLegacy.CapOrder("restockProfiles")),
        new(["restockProfiles", "*", "items"], WorkspaceImportLimits.MaxRestockItemsPerProfile, WorkspaceBackupLegacy.CapOrder("restockProfiles", "*", "items"))
    ];

    // The legacy export never reported this section as over a limit; the file is refused on import instead.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    public IEnumerable<ExportOverLimit> OverLimits(JsonElement? captured, BackupCaptureContext context) => [];

    // The legacy export wrote every profile that holds targets, for every audience and every character.
    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var workspace = context.Workspace;
        var profiles = (await models.Current<RestockProfile>(profile => profile.WorkspaceId == workspace).WaitAsync(cancellationToken))
            .Where(profile => profile.Items.Length > 0).OrderBy(profile => profile.CharacterId.Value).Select(RestockProfileExport.From).ToArray();
        return profiles.Length == 0 ? null : JsonSerializer.SerializeToElement(profiles, context.Json);
    }

    // Binds as the legacy deserialization did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<RestockProfileExport[]>(json);

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // One setting per character, matched by the character's name; there is no capacity beyond what the legacy comparison counted.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Settings) { Placement = BackupRowPlacement.Keyed }];

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (value.Deserialize<RestockProfileExport[]>(side.Json) ?? []).Where(profile => profile is not null).Select(profile => new BackupEntry(
            null, side.Who(profile.CharacterId) ?? string.Empty,
            Text(profile.Items.OrderBy(item => item.ItemId).Select(item => new object?[] { item.ItemId, item.ItemName, item.TargetQuantity, item.Note }).ToArray()),
            JsonSerializer.SerializeToElement(profile, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var workspace = context.Workspace;
        var code = WorkspaceImportWarnings.RestockCharacterNotFound;
        BackupSectionPlan Refused(string text) => new([], 0, code) { Refusal = text };

        if (value.Deserialize<RestockProfileExport[]>(context.Json) is not { } profiles) return new([], 0, code) { Summaries = [] };
        int restored = 0, skipped = 0;
        var events = new List<EventForEventSourceId>();
        var validator = new SaveRestockProfileValidator();
        var seen = new HashSet<Guid>();
        var owners = new HashSet<CharacterId>();
        foreach (var profile in profiles)
        {
            if (profile is not { Items: not null } || profile.Items.Any(item => item is null) || !seen.Add(profile.CharacterId))
                return Refused($"The restock profiles section {Invalid}");
            var items = profile.Items.Select(item => new RestockTargetInput(item.ItemId, item.ItemName, item.TargetQuantity, item.Note)).ToArray();
            // The rows are checked even when the character is unknown, so a bad file is refused, not half read.
            var owner = context.RawCharacter(profile.CharacterId);
            if (!validator.Validate(new SaveRestockProfile(workspace, [owner ?? CharacterId.New()], items)).IsValid)
                return Refused($"The restock profiles section {Invalid}");
            if (owner is null)
            {
                skipped++;
                continue;
            }

            // A character has one profile; two profiles for one character would leave whichever came last.
            if (!owners.Add(owner)) return Refused($"The restock profiles section {Invalid}");
            events.Add(new(RestockProfileId.For(workspace, owner), new RestockProfileSaved(workspace, owner, [.. items.Select(item => item.ToTarget())])) { Occurred = profile.SavedAt });
            restored++;
        }

        // The legacy row (restored profiles, skipped profiles) is written only when something was restored or skipped. One profile is one
        // event, so the default row matches; each skipped profile is one warning of the missing-character code.
        return new(events, skipped, code) { Summaries = restored + skipped > 0 ? null : [] };
    }

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);
}
