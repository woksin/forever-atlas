using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Characters.Roster.Sources.Backup;

/// <summary>One pinned section source of a character, as the backup file holds it (ADR 0151). A copy of the central export row.
/// The section is nullable only so that a file that leaves it out is refused instead of read as the first section.</summary>
internal sealed record SectionSourcePreferenceBackup(Guid CharacterId, SourcedSection? Section, string Source)
{
    internal static IEnumerable<SectionSourcePreferenceBackup> From(CharacterDetail character) =>
        character.Sources is not { } sources ? [] : Enum.GetValues<SourcedSection>()
            .Where(section => sources.Pinned(section) is not null)
            .Select(section => new SectionSourcePreferenceBackup(character.Id.Value, section, sources.Pinned(section)!));

    // The live command's rule for a source name, and a section the file names: a pin cannot be cleared by a file.
    internal static bool IsWellFormed([NotNullWhen(true)] SectionSourcePreferenceBackup? pin) =>
        pin is { Section: not null } && pin.CharacterId != Guid.Empty && Enum.IsDefined(pin.Section.Value) &&
        PinSectionSourceValidator.IsSourceName(pin.Source);
}

/// <summary>
/// The section source each character pins. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportPlan.AddSectionSourcePreferences</c>, the <c>SectionSourcePreferences</c> rows of <c>WorkspaceMerge</c>).
/// The key is omitted from the file when nothing is pinned.
/// </summary>
[Scoped]
public sealed class SectionSourcePreferencesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.SectionSourcePreferences;

    public int MaximumEntries => WorkspaceImportLimits.MaxSectionSourcePreferences;

    // The legacy step resolved characters through the identity rows alone.
    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore step 300, compare 350; no admission, shape or typed check.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules =>
        [new([Name], WorkspaceImportLimits.MaxSectionSourcePreferences, WorkspaceBackupLegacy.CapOrder("sectionSourcePreferences"))];

    // Legacy Rows: one choice for the whole section, matched by key alone, capped.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Settings, WorkspaceImportLimits.MaxSectionSourcePreferences) { Placement = BackupRowPlacement.Keyed }];

    // No raw shape or typed check existed: a malformed value is the unreadable-file refusal of the binding.
    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var rows = new List<SectionSourcePreferenceBackup>();
        foreach (var character in context.Characters)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await models.GetInstanceById<CharacterDetail>(character.Id).WaitAsync(cancellationToken) is { } detail &&
                detail.WorkspaceId == context.Workspace && detail.IsDemo == context.IsDemo)
                rows.AddRange(SectionSourcePreferenceBackup.From(detail));
        }

        return rows.Count == 0 ? null : JsonSerializer.SerializeToElement(rows.ToArray(), context.Json);
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [.. (Read(value, side.Json) ?? []).Where(pin => pin is not null).Select(pin =>
        new BackupEntry(null, JsonSerializer.Serialize(new object?[] { side.Who(pin.CharacterId), pin.Section }), pin.Source, JsonSerializer.SerializeToElement(pin, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        const string code = WorkspaceImportWarnings.SectionSourceCharacterNotFound;
        if (Read(value, context.Json) is not { } pins) return new([], 0, code) { Summaries = [] };

        var events = new List<EventForEventSourceId>();
        var seen = new HashSet<(Guid, SourcedSection)>();
        var skipped = 0;
        foreach (var pin in pins)
        {
            if (!SectionSourcePreferenceBackup.IsWellFormed(pin) || pin.Section is not { } section || !seen.Add((pin.CharacterId, section)))
                return new([], 0, code) { Refusal = $"A pinned section source {Invalid}" };
            // The legacy step used the identity the file names, whether or not the workspace has retired it.
            if (context.RawCharacter(pin.CharacterId) is not { } owner)
            {
                skipped++;
                continue;
            }

            events.Add(new(owner, new SectionSourcePreferenceSet(section, pin.Source)));
        }

        // One event per pin, so the legacy single row stands; it was reported only when something was restored or skipped.
        return new(events, skipped, code) { Summaries = events.Count + skipped == 0 ? [] : null };
    }

    // The pins need no check of the destination when merging.
    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    // The file's reader binds names without regard to case.
    static SectionSourcePreferenceBackup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<SectionSourcePreferenceBackup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });
}
