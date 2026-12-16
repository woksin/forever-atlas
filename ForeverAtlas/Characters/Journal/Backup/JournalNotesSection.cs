using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Characters.Journal.Backup;

/// <summary>
/// The private character journal. Only a private export carries it and only a standalone restore takes it; a merge never adds private notes to another
/// workspace. Shadowed until the central step is released (legacy <c>WorkspaceImportPlan.Builder.AddJournalNotes</c>). A note's session is the
/// stream <see cref="Farming.Sessions.Backup.FarmSessionsSection"/> restored, so the two release together.
/// </summary>
[Scoped]
public sealed class JournalNotesSection(IReadModels models, IEventLog eventLog, IEventTypes eventTypes) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.JournalNotes;

    public int MaximumEntries => JournalNoteBook.MaximumNotes;

    // The sessions the notes point at and the characters that own the notes.
    public IReadOnlyList<string> DependsOn => ["farmSessions", "characterIdentities", "characterIdentityDecisions"];

    // Restore step 490, no compare step, admission, shape or typed check; NotMerged slot 40.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new([Name], JournalNoteBook.MaximumNotes, WorkspaceBackupLegacy.CapOrder("journalNotes")),
        new([Name, "*", "details", "tags"], JournalNoteDetails.MaxTags, WorkspaceBackupLegacy.CapOrder("journalNotes", "*", "details", "tags"))
    ];

    // A merge only reports the section as not merged.
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [];

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<JournalNoteExport[]>(json);

    // The notes are derived once per run, so the written value and the over-limit report agree.
    Task<JournalNoteExport[]?> Notes(BackupCaptureContext context, CancellationToken cancellationToken) =>
        context.Shared("journalNotes.notes", async token =>
        {
            var read = await FarmSessionCaptureRead.Shared(context, models, eventLog, eventTypes, token);
            var book = await models.GetInstanceById<JournalNoteBook>(context.Workspace.Value).WaitAsync(token);
            return JournalNoteExport.From(book, read.Sessions, read.Index, read.Backup.Sessions);
        }, cancellationToken);

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        // Internal snapshots, such as the merge comparison, never carry private notes. Only the private backup opts in.
        if (context.Audience != BackupAudience.PrivateExport) return null;
        return await Notes(context, cancellationToken) is { } notes ? JsonSerializer.SerializeToElement(notes, context.Json) : null;
    }

    // Payload-free: the count comes from the run's memo, which Capture has already completed.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement? captured, BackupCaptureContext context) =>
        context.Audience == BackupAudience.PrivateExport &&
        Notes(context, CancellationToken.None).GetAwaiter().GetResult() is { Length: > JournalNoteBook.MaximumNotes } notes
            ? [new(Name, notes.Length, JournalNoteBook.MaximumNotes)] : [];

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<JournalNoteExport>());

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text };

        // Only a standalone restore takes private notes. A merge must not silently add them to another workspace.
        var notes = value.Deserialize<JournalNoteExport[]>(new JsonSerializerOptions(context.Json) { PropertyNameCaseInsensitive = true }) ?? [];
        if (context.IsMerge || notes.Length == 0) return new([], 0, string.Empty) { Summaries = [] };
        if (notes.Length > JournalNoteBook.MaximumNotes) return Refused($"The character journal section {Invalid}");

        var sessions = context.Published("farmSessions");
        var events = new List<EventForEventSourceId>();
        var seen = new HashSet<Guid>();
        foreach (var note in notes)
        {
            if (note is null || !note.IsValid() || !seen.Add(note.Id) || context.Entered(note.CharacterId) is not { } owner)
                return Refused($"A character journal note {Invalid}");
            var details = note.Details.Normalized() with { SessionId = RestoredSession(note, sessions) };
            events.Add(new(context.Workspace, new JournalNoteRestored(new(new(note.Id), owner, details, note.CreatedAt, note.EditedAt, note.PinnedAt, note.InGame), FromBackup: true)));
        }
        return new(events, 0, string.Empty) { Summaries = [new(Name, notes.Length, 0)] };
    }

    // The stream the session was restored to, only when the note's owner owns the session, as the legacy map held it ("owner|stream").
    static FarmSessionId? RestoredSession(JournalNoteExport note, IReadOnlyDictionary<string, string> sessions)
    {
        if (note.Details.SessionId is not { } portable ||
            !sessions.TryGetValue($"{FarmSessionsSection.JournalSessionPrefix}{portable.Value:N}", out var match) ||
            match.Split('|') is not [var owner, var stream] || !Guid.TryParse(owner, out var ownerId) || ownerId != note.CharacterId ||
            !Guid.TryParse(stream, out var streamId))
            return null;
        return new FarmSessionId(streamId);
    }
}
