using System.Text.Json;
using System.Text.Json.Serialization;

namespace ForeverAtlas.Workspaces.PlayersMet;

// Keep the Players Met command bodies on the original Guid parser, not the more permissive concept parser.
internal sealed class PlayersMetWorkspaceIdJsonConverter : JsonConverter<WorkspaceId>
{
    public override bool HandleNull => true;

    public override WorkspaceId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        new(reader.GetGuid());

    public override void Write(Utf8JsonWriter writer, WorkspaceId value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Value);
}
