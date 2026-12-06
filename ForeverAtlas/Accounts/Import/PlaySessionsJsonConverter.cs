using System.Text.Json;
using System.Text.Json.Serialization;
using ForeverAtlas.Agenda.PlaySessions.Observing;

namespace ForeverAtlas.Accounts.Import;

/// <summary>Bad optional receipt data must not poison a canonical export or workspace backup.</summary>
public sealed class PlaySessionsJsonConverter : JsonConverter<ExportedPlaySessions>
{
    public override ExportedPlaySessions? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var fields = new JsonFields(document.RootElement);
        return fields.Section(fields.IsPartial());
    }

    public override void Write(Utf8JsonWriter writer, ExportedPlaySessions value, JsonSerializerOptions options) => JsonSerializer.Serialize(writer, value, options);

    sealed class JsonFields(JsonElement node) : PlaySessionFields
    {
        internal bool IsPartial() => string.Equals(Text("completeness"), "partial", StringComparison.OrdinalIgnoreCase) ||
            Integer("completeness") == (int)SectionCompleteness.Partial;

        JsonElement Field(string name) => node.ValueKind == JsonValueKind.Object &&
            (node.TryGetProperty(name, out var value) || node.TryGetProperty(char.ToUpperInvariant(name[0]) + name[1..], out value)) ? value : default;

        protected override long? Integer(string field) => Field(field) is { ValueKind: JsonValueKind.Number } value && value.TryGetInt64(out var number) ? number : null;

        protected override string? Text(string field)
        {
            if (Field(field) is not { ValueKind: JsonValueKind.String } value) return null;
            try { return value.GetString(); }
            catch (InvalidOperationException) { return null; } // Invalid UTF-16 escape in optional text.
        }

        protected override DateTimeOffset? Timestamp(string field)
        {
            if (Field(field) is not { ValueKind: JsonValueKind.String } value) return null;
            try { return value.TryGetDateTimeOffset(out var at) ? at : null; }
            catch (InvalidOperationException) { return null; }
        }

        protected override IEnumerable<PlaySessionFields>? Rows(string field, int maximum) => Field(field) is { ValueKind: JsonValueKind.Array } array
            ? array.EnumerateArray().Take(maximum).Select(row => new JsonFields(row)) : null;

        protected override SessionPlayedTime? Played(DateTimeOffset started, DateTimeOffset ended) =>
            new JsonFields(Field("playedTime")).PlayedBetween("from", "to", "seconds", started, ended);
    }
}
