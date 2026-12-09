using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Notifications.Delivery.Preferences.Backup;

/// <summary>
/// The notification delivery policy of the workspace: one value, taken or kept as a whole. Its destination is the protected read of the
/// merge command. Legacy: capture Exporting.cs (notificationDelivery), restore WorkspaceImportPlan.AddNotificationDelivery,
/// compare WorkspaceMerge.CompareSettings (guarded setting), overlay WorkspaceMergeGuards.Over.
/// </summary>
[Scoped]
public sealed class NotificationDeliverySection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => "notificationDelivery";

    // A singleton: the legacy list of caps has no row for it.
    public int MaximumEntries => 1;

    public IReadOnlyList<string> DependsOn => [];

    // Restore step 100, compare step 130, no admission, no shape or typed check (legacy table).
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules => [];

    public IReadOnlyList<BackupMergeGroup> MergeGroups => [new(Name, BackupMergeGroupKind.GuardedSettings)];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var delivery = await models.GetInstanceById<NotificationDeliveryPreferences>(context.Workspace.Value).WaitAsync(cancellationToken);
        return delivery is null ? null : JsonSerializer.SerializeToElement(Row.From(delivery), context.Json);
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The legacy deserialization of the file; a value that does not bind refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<Row>(json);

    // The protected read stands in for the advisory snapshot; no read removes it.
    public BackupGuarded? Guarded(BackupGuardedReads reads, JsonSerializerOptions json) =>
        new(reads.Get<NotificationDeliveryPreferences>() is { } delivery ? JsonSerializer.SerializeToElement(Row.From(delivery), json) : null);

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [new(null, string.Empty, JsonSerializer.Serialize(value.Deserialize<Row>(side.Json)!, side.Json), value)];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => selected.First().Value;

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var delivery = value.Deserialize<Row>(context.Json)!;
        var set = new SetNotificationDeliveryPreferences(context.Workspace, delivery.QuietEnabled, new(delivery.StartMinute), new(delivery.EndMinute),
            delivery.DaysMask, delivery.GroupingEnabled);
        if (!new SetNotificationDeliveryPreferencesValidator().Validate(set).IsValid)
            return new([], 0, string.Empty) { Refusal = $"The notification delivery section {Invalid}" };

        return new([new(context.Workspace, new NotificationDeliveryPreferencesSet(set.QuietEnabled, set.StartMinute.Value, set.EndMinute.Value, set.DaysMask, set.GroupingEnabled))],
            0, string.Empty);
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    /// <summary>The file's shape of the value; a slice-local copy of the central export row.</summary>
    internal sealed record Row(bool QuietEnabled, int StartMinute, int EndMinute, int DaysMask, bool GroupingEnabled)
    {
        internal static Row From(NotificationDeliveryPreferences delivery) =>
            new(delivery.QuietEnabled, delivery.StartMinute, delivery.EndMinute, delivery.DaysMask, delivery.GroupingEnabled);
    }
}
