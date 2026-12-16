using System.Globalization;
using Cratis.Chronicle;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.Journal.InGame;

/// <summary>Stable receipt for the original addon note, independent of the workspace or its character links.</summary>
public record QuickNoteSourceKey(Guid Value) : ConceptAs<Guid>(Value)
{
    internal static QuickNoteSourceKey For(AccountAlias account, SourceCharacterKey character, ExportedQuickNote note) =>
        new(ObservationIdentifier.ForSource("quick-note-source", account.Value, character.Value,
            note.NotedAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), note.Text.Value));

    internal Tag Tag => $"quick-note:{Value:N}";

    internal JournalNoteId InWorkspace(WorkspaceId workspace) => new(ObservationIdentifier.For("quick-note", workspace, Value.ToString("N")));
}
