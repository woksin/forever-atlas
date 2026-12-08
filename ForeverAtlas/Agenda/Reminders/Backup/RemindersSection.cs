using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders.Creating;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Reminders.Recurring;
using ForeverAtlas.Agenda.Reminders.Snoozing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Agenda.Reminders.Backup;

/// <summary>An open reminder as the backup file holds it. A copy of the central export row.</summary>
internal sealed record ReminderBackup(
    Guid Id, Guid? CharacterId, string Text, DateTimeOffset DueAt, DateTimeOffset CreatedAt, DateTimeOffset? SnoozedUntil,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ReminderRecurrence? Recurrence = null)
{
    internal static ReminderBackup From(Reminder reminder) =>
        new(reminder.Id.Value, reminder.CharacterId?.Value, reminder.Text, reminder.DueAt, reminder.CreatedAt, reminder.SnoozedUntil, reminder.Recurrence);
}

/// <summary>The open reminders. A reminder restores as one to three events (create or recurring create, and a snooze), so the section
/// reports its own summary row of reminders, and an unplaceable owner counts as skipped.</summary>
[Scoped]
public sealed class RemindersSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.Reminders;

    public int MaximumEntries => WorkspaceImportLimits.MaxReminders;

    public IReadOnlyList<string> DependsOn => [];

    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules => [new([Name], WorkspaceImportLimits.MaxReminders, WorkspaceBackupLegacy.CapOrder("reminders"))];

    // The reminders are keyed by their text and owner, with the owner part of the key: no landing on a character.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, WorkspaceImportLimits.MaxReminders) { Placement = BackupRowPlacement.Keyed }];

    // No raw shape or typed check existed: a malformed value is the unreadable-file refusal of the binding.
    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        // Only what the player set and still has; completed reminders are not state to restore.
        var open = (await models.Current<Reminder>(reminder => reminder.WorkspaceId == context.Workspace).WaitAsync(cancellationToken))
            .Where(reminder => reminder.CompletedAt is null).DistinctBy(reminder => reminder.Id);
        var reminders = open.OrderBy(reminder => reminder.CreatedAt).ThenBy(reminder => reminder.Id.Value).Select(ReminderBackup.From).ToArray();
        return reminders.Length == 0 ? null : JsonSerializer.SerializeToElement(reminders, context.Json);
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [.. (Read(value, side.Json) ?? []).Where(reminder => reminder is not null)
        .Select(reminder => new BackupEntry(null,
            Text(Normalised(reminder.Text), side.Who(reminder.CharacterId)),
            Text(reminder.Text.Trim(), Instant(reminder.DueAt), Instant(reminder.SnoozedUntil)),
            JsonSerializer.SerializeToElement(reminder, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var reminders = Read(value, context.Json) ?? [];
        if (reminders.Length > WorkspaceImportLimits.MaxReminders) return Refused($"The reminders section {Invalid}");
        var workspace = context.Workspace;
        int restored = 0, skipped = 0;
        var events = new List<EventForEventSourceId>();
        var validator = new CreateReminderValidator();
        var seen = new HashSet<Guid>();
        foreach (var reminder in reminders)
        {
            if (reminder is null || reminder.Id == Guid.Empty || reminder.CharacterId == Guid.Empty || reminder.CreatedAt == default || !seen.Add(reminder.Id))
                return Refused($"A reminder {Invalid}");
            var owner = reminder.CharacterId is { } old ? context.Character(old) : null;
            if (!TryPlanReminder(workspace, reminder, owner, validator, context, out var planned))
                return Refused($"The reminder \"{Shown(reminder.Text)}\" {Invalid}");

            if (reminder.CharacterId is not null && owner is null)
            {
                skipped++;
                continue;
            }

            events.AddRange(planned);
            restored++;
        }

        // The legacy row exists only when something was restored or skipped, and counts reminders, not events.
        return new(events, 0, string.Empty)
        {
            Summaries = restored + skipped > 0 ? [new(Name, restored, skipped)] : [],
            Warnings = skipped > 0 ? new Dictionary<string, int> { [WorkspaceImportWarnings.ReminderCharacterNotFound] = skipped } : new Dictionary<string, int>()
        };
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, Cratis.Arc.Commands.ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    static bool TryPlanReminder(WorkspaceId workspace, ReminderBackup snapshot, CharacterId? owner, CreateReminderValidator validator,
        BackupRestoreContext context, out IEnumerable<EventForEventSourceId> events)
    {
        events = [];
        var create = new CreateReminder(workspace, owner, snapshot.Text, snapshot.DueAt);
        if (!validator.Validate(create).IsValid) return false;
        if (snapshot.Recurrence is { } rule && ReminderSchedule.Parse(rule) is null) return false;

        // A merge salts the id with the file, as every entry with an id of its own (ADR 0161).
        ReminderId id = ObservationIdentifier.For("imported-reminder", workspace, context.Old(snapshot.Id));
        var open = new Reminder(id, workspace, owner, create.Text.Value, snapshot.DueAt, snapshot.CreatedAt, Recurrence: snapshot.Recurrence);
        if (!TryPlanSnooze(open, snapshot.SnoozedUntil, out var snoozed)) return false;

        IEnumerable<EventForEventSourceId> created = snapshot.Recurrence is { } recurrence
            ? new CreateRecurringReminder(workspace, owner, snapshot.Text, recurrence).Events(id, snapshot.DueAt)
            : [create.Event(id)];
        events = (snoozed is null ? created : created.Append(new(id, snoozed))).Select(@event => At(@event, snapshot.CreatedAt));
        return true;
    }

    static bool TryPlanSnooze(Reminder reminder, DateTimeOffset? until, out ReminderSnoozed? snoozed)
    {
        snoozed = null;
        if (until is null) return true;
        // Use the snapshot's creation time, not the import clock: a portable snooze may now be past.
        var snooze = new SnoozeReminder(reminder.Id, until.Value, reminder.Recurrence is null ? null : reminder.DueAt);
        return snooze.Decide(reminder, reminder.CreatedAt).TryGetResult(out snoozed);
    }

    static BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text };

    // Entered text keeps the time it was entered, as the read models show it.
    static EventForEventSourceId At(EventForEventSourceId @event, DateTimeOffset occurred) =>
        new(@event.EventSourceId, @event.Event) { Occurred = occurred };

    // Refusals quote the file; keep the quote short and on one line.
    static string Shown(string? text) =>
        string.Concat((text ?? string.Empty).Where(character => !char.IsControl(character)).Take(60));

    // Texts are the same when they read the same: case and spacing do not make a second reminder.
    static string Normalised(string? name) =>
        string.Join(' ', (name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    static long? Instant(DateTimeOffset? at) => at?.ToUnixTimeMilliseconds();

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);

    // The file's reader binds names without regard to case.
    static ReminderBackup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<ReminderBackup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });
}
