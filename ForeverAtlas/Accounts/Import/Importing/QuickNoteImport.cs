using System.Globalization;
using Cratis.Arc.Validation;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Monads;
using ForeverAtlas.Characters.Journal;
using ForeverAtlas.Characters.Journal.InGame;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.Importing;

sealed class QuickNoteImport(IEventLog log, IEventTypes eventTypes)
{
    const string AddonSource = "forever-atlas-addon";

    internal static bool Valid(AccountExport export, ExportedCharacter character) => character.Sections?.QuickNotes is not { } notes ||
        (export.Source?.Id.Value == AddonSource && notes.Length <= ExportedQuickNote.MaximumNotes &&
            notes.All(note => note is not null && note.IsValid() && note.NotedAt <= export.ExportedAt));

    static Dictionary<JournalNoteId, QuickNoteNotedInGame> Candidates(ImportAccountExport command, Func<CharacterId, CharacterId> route)
    {
        var candidates = new Dictionary<JournalNoteId, QuickNoteNotedInGame>();
        foreach (var character in command.Export.Characters)
        {
            if (character.Sections.QuickNotes is not { Length: > 0 } notes || !Valid(command.Export, character)) continue;
            var source = CharacterId.For(command.WorkspaceId, command.Export.AccountAlias, character.SourceCharacterKey);
            foreach (var note in notes)
            {
                var id = new JournalNoteId(ObservationIdentifier.For("quick-note", command.WorkspaceId, source.Value.ToString("N"),
                    note.NotedAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), note.Text.Value));
                candidates.TryAdd(id, new(id, route(source), note.Text, note.Zone, note.NotedAt));
            }
        }
        return candidates;
    }

    internal async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Append(
        ImportAccountExport command, IEnumerable<EventForEventSourceId> observations, Func<CharacterId, CharacterId> route,
        JournalNoteBook? book, CancellationToken cancellationToken)
    {
        var candidates = Candidates(command, route);
        if (candidates.Count == 0) return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(observations);
        await RemovePreviouslyImported(command.WorkspaceId, candidates, cancellationToken);

        var activeNotes = book?.Notes ?? [];
        foreach (var note in activeNotes) candidates.Remove(note.Id);
        if (candidates.Count + activeNotes.Length > JournalNoteBook.MaximumNotes)
            return ValidationResult.Error($"Remove journal notes first. The workspace holds up to {JournalNoteBook.MaximumNotes} notes.",
                [nameof(ImportAccountExport.Export)], reasonDetail: "journal-limit");
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(
            observations.Concat(candidates.Values.Select(note => new EventForEventSourceId(command.WorkspaceId, note) { Tags = [ReceiptTag(note.Id)] })));
    }

    async Task RemovePreviouslyImported(WorkspaceId workspace, Dictionary<JournalNoteId, QuickNoteNotedInGame> candidates, CancellationToken cancellationToken)
    {
        // Read authoritative receipts, not the current journal: even deleted notes must not return.
        var type = eventTypes.GetEventTypeFor(typeof(QuickNoteNotedInGame));
        const int pageSize = 128;
        foreach (var group in candidates.Keys.ToArray().Chunk(pageSize))
        {
            var filter = new EventSequenceFilter(workspace, EventTypes: [type], Tags: group.Select(ReceiptTag));
            var page = await log.GetPage(EventSequencePageRequest.Backward(null, pageSize, filter), cancellationToken);
            foreach (var item in page.Events)
                if (item.Content is QuickNoteNotedInGame note) candidates.Remove(note.Id);
        }
    }

    static Tag ReceiptTag(JournalNoteId id) => $"quick-note:{id.Value:N}";
}
