using System.Text.Json;
using System.Text.Json.Serialization;

namespace ForeverAtlas.Farming.Routes;

// Authored routes already use GUIDs on the wire; catalog routes continue to use ordinary string IDs.
internal sealed class AuthoredFarmRouteIdJsonConverter : JsonConverter<FarmRouteId>
{
    public override bool HandleNull => true;

    public override FarmRouteId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String && reader.TryGetGuid(out var id)
            ? new(id.ToString("D"))
            : throw new JsonException();

    public override void Write(Utf8JsonWriter writer, FarmRouteId value, JsonSerializerOptions options) =>
        writer.WriteStringValue(FarmRouteId.ToAuthoredGuid(value));
}
