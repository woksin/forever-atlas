using ForeverAtlas.Agenda.PlaySessions.Observing;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

internal sealed class PlaySessionLuaFields(SavedVariablesFields fields) : PlaySessionFields
{
    internal static ExportedPlaySessions? Read(SavedVariablesFields sections) =>
        sections.TableOrNull("playSessions") is { } section
            ? new PlaySessionLuaFields(section).Section(section.Take("completeness") is LuaString { Value: "partial" }) : null;

    protected override long? Integer(string field) => (fields.Take(field) as LuaNumber)?.Integer;

    protected override string? Text(string field) => (fields.Take(field) as LuaString)?.Value;

    protected override DateTimeOffset? Timestamp(string field) =>
        Integer(field) is > 0 and <= 253_402_300_799 and var at ? DateTimeOffset.FromUnixTimeSeconds(at) : null;

    protected override IEnumerable<PlaySessionFields>? Rows(string field, int maximum) =>
        fields.BoundedRowsOrNull(field, row => new PlaySessionLuaFields(row), maximum);

    protected override SessionPlayedTime? Played(DateTimeOffset started, DateTimeOffset ended) =>
        PlayedBetween("playedFrom", "playedTo", "playedSeconds", started, ended);
}
