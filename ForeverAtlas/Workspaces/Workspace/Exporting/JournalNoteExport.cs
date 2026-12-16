using System.Text.Json.Serialization;
using ForeverAtlas.Characters.Journal;
using ForeverAtlas.Characters.Journal.InGame;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>Private backup of a current note. A session reference uses the session's portable backup id.</summary>
public record JournalNoteExport(Guid Id, Guid CharacterId, JournalNoteDetails Details,
    DateTimeOffset CreatedAt, DateTimeOffset? EditedAt, DateTimeOffset? PinnedAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] InGameJournalNote? InGame = null)
{
    internal bool IsValid() => Id != Guid.Empty && CharacterId != Guid.Empty && CreatedAt != default &&
        JournalNoteDetails.IsValid(Details) && (InGame?.IsValid() ?? true);

    internal static JournalNoteExport[]? From(JournalNoteBook? book, FarmSession[] sessions, FarmSessionBackupIndex? index, FarmSessionExport[]? backups)
    {
        if (book?.Notes is not { Length: > 0 } notes) return null;
        var originals = (index?.Entries ?? []).ToDictionary(entry => entry.StreamId, entry => entry.SessionId);
        var backedUp = (backups ?? []).Select(session => (session.Id, session.CharacterId)).ToHashSet();
        var portable = sessions.Where(session => session.CharacterId is not null)
            .ToDictionary(session => session.Id, session => (Id: originals.GetValueOrDefault(session.Id.Value, session.Id.Value), Owner: session.CharacterId!.Value));
        FarmSessionId? Reference(JournalNote note) => note.Details.SessionId is { } stream && portable.TryGetValue(stream, out var session) &&
            session.Owner == note.CharacterId.Value && backedUp.Contains((session.Id, session.Owner)) ? new(session.Id) : null;
        return [.. notes.OrderBy(note => note.Id.Value).Select(note => new JournalNoteExport(note.Id.Value, note.CharacterId.Value,
            note.Details with { SessionId = Reference(note) }, note.CreatedAt, note.EditedAt, note.PinnedAt, note.InGame))];
    }
}
