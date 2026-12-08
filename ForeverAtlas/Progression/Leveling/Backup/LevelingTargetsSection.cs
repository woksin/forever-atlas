using System.Collections.Immutable;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces.Workspace;
using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Progression.Leveling.Backup;

[Scoped]
public sealed class LevelingTargetsSection(IReadModels models) : IWorkspaceBackupSection
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.Strict };
    public string Name => "levelingTargets";

    public int MaximumEntries => LevelingTarget.MaximumTargets;
    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // The legacy slots: restored in the feature-section step (260), compared between roster plans and account goals,
    // admitted right after the talent plans, validated after the raw turn-ins check.
    public WorkspaceBackupPosition Position => new(Restore: 260, Compare: 210, Admission: 20, Shape: 20);

    // No cap rule: an oversized array reaches Validate, so the refusal text stays the generic unreadable-file one.
    public IReadOnlyList<BackupCapRule> CapRules => [];

    public string? Validate(JsonElement value, BackupValidationPhase phase) =>
        phase == BackupValidationPhase.Shape && !IsValid(value) ? UnreadableFile : null;

    bool IsValid(JsonElement value)
    {
        try
        {
            if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() > MaximumEntries) return false;
            var owners = new HashSet<Guid>();
            foreach (var item in value.EnumerateArray())
                if (item.Deserialize<Row>(Json) is not { } row || row.CharacterId == Guid.Empty || !owners.Add(row.CharacterId) ||
                    row.Date.Year is < 2020 or > 2100 || !new TargetLevel(row.Level).IsSupported) return false;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => value.EnumerateArray().Select(item =>
    {
        var row = item.Deserialize<Row>(Json)!;
        return new BackupEntry(row.CharacterId, string.Empty, FormattableString.Invariant($"{row.Level}:{row.Date:yyyy-MM-dd}"), item);
    }).ToArray();

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public async Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        var additions = events.Where(entry => entry.Event is LevelingTargetSet).ToArray();
        if (additions.Length == 0) return null;
        if (additions.Any(entry => entry.EventSourceId.Value != workspace.Value.ToString("D") ||
            ((LevelingTargetSet)entry.Event).WorkspaceId != workspace)) return TargetsChanged();
        var availability = await WorkspaceMergeChecks.Execute<LevelingMergeTargetAvailability>(pipeline,
            new CheckLevelingMergeTargetCapacity(workspace, additions.Length), cancellationToken);
        if (!availability.HasCapacity) return TargetsChanged();
        var owners = additions.Select(entry => ((LevelingTargetSet)entry.Event).Target.CharacterId).ToArray();
        if (owners.Distinct().Count() != owners.Length || owners.Any(availability.OwnersWithTargets.Contains)) return TargetsChanged();

        // The plan establishes new owners. Guard the character detail for each pre-existing indexed owner.
        foreach (var owner in owners.Where(owner => WorkspaceContents.OwnsCharacter(contents, owner)))
            if (await WorkspaceMergeChecks.Execute<CharacterDetailMergeStatus>(pipeline,
                new CheckCharacterDetailMergeEligibility(workspace, owner), cancellationToken) != CharacterDetailMergeStatus.ActiveInWorkspace)
                return ValidationResult.Error("A leveling target character changed in the destination. Preview the merge again.", reasonDetail: "levelingTargetOwnerChanged");
        return null;
    }

    static ValidationResult TargetsChanged() =>
        ValidationResult.Error("Leveling targets changed in the destination. Preview the merge again.", reasonDetail: "levelingTargetsChanged");

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var book = await models.GetInstanceById<LevelingTargetBook>(context.Workspace.Value).WaitAsync(cancellationToken);
        var rows = book?.Entries.Where(t => context.SelectedCharacterIds.Contains(t.CharacterId.Value)).OrderBy(t => t.CharacterId.Value)
            .Select(t => new Row(t.CharacterId.Value, t.Level.Value, t.Date.Value)).ToArray();
        return rows is { Length: > 0 } ? JsonSerializer.SerializeToElement(rows, Json) : null;
    }

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        // A value that fails validation is refused as a whole, the way the central importer reports it.
        if (!IsValid(value)) throw new JsonException();
        var workspace = context.Workspace;
        var destinations = new HashSet<CharacterId>();
        var events = new List<EventForEventSourceId>();
        foreach (var item in value.EnumerateArray())
        {
            var row = item.Deserialize<Row>(Json)!;
            if (context.Character(row.CharacterId) is not { } owner) continue;
            if (!destinations.Add(owner)) throw new JsonException();
            var target = new LevelingTarget(owner, new(row.Level), new(row.Date));
            events.Add(new(workspace, new LevelingTargetSet(workspace, StoredLevelingTarget.From(target))));
        }
        return new(events, value.GetArrayLength() - events.Count, "levelingTargetCharacterUnavailable");
    }

    const string UnreadableFile = "The file could not be read as a Forever Atlas workspace export.";

    sealed record Row(Guid CharacterId, int Level, DateOnly Date);
}

[Command, ProtocolOnly]
internal sealed record CheckLevelingMergeTargetCapacity(WorkspaceId WorkspaceId, int AdditionCount)
{
    public LevelingMergeTargetAvailability Handle([LookUpBy(nameof(WorkspaceId))] LevelingTargetState? targets)
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }

        if ((targets?.Count ?? 0) + AdditionCount > LevelingTarget.MaximumTargets)
            return new(false, ImmutableHashSet<CharacterId>.Empty);

        // Keep one workspace snapshot so the section can check prior targets in planned event order.
        return new(true, targets?.Targets.Values.Select(target => target.CharacterId).ToImmutableHashSet() ?? ImmutableHashSet<CharacterId>.Empty);
    }
}

internal sealed record LevelingMergeTargetAvailability(bool HasCapacity, ImmutableHashSet<CharacterId> OwnersWithTargets);
