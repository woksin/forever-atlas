using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;

namespace ForeverAtlas.Today.Export.HtmlSnapshot;

// Aliases are local to this document. Never derive a published label from a player or character GUID.
internal sealed class SnapshotCharacterLabels(IReadOnlyList<CharacterDetail> roster, bool includeNames)
{
    readonly Dictionary<CharacterId, string> _labels = roster.Where(row => row.RetiredAt is null)
        .Select((row, index) => (row.Id, Label: includeNames && IsName(row.Name.Value) ? row.Name.Value : Alias(index)))
        .ToDictionary(row => row.Id, row => row.Label);

    internal string? For(CharacterId? id) => id is not null && _labels.TryGetValue(id, out var label) ? label : null;

    static bool IsName(string value) => value is { Length: > 0 and <= 24 } && value.All(char.IsLetter);

    static string Alias(int index) => $"#{(index + 1).ToString(CultureInfo.InvariantCulture)}";
}
