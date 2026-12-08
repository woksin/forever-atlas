using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Chronicle.Events;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workspaces.PlayersMet.Forgetting;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ForgetPlayersMet(
    WorkspaceId WorkspaceId,
    [property: NotAudited, JsonConverter(typeof(PlayerPersonIdJsonConverter))] PlayerPersonId? Person = null) : ICanProvideEventSourceId
{
    [JsonConverter(typeof(PlayersMetWorkspaceIdJsonConverter))]
    public WorkspaceId WorkspaceId { get; init; } = WorkspaceId ?? ForeverAtlas.Workspaces.WorkspaceId.NotSet;

    public EventSourceId GetEventSourceId() => new(WorkspaceId.Value);

    public Task<IEnumerable<object>> Handle(
        WorkspaceContents? workspace, PlayersMetStore store, TimeProvider clock, ICommandContextAccessor context) =>
        Person?.Value is <= 0
            ? throw new PlayersMetRequestFailure(PlayersMetRequestFailure.InvalidPerson)
            : PlayersMetCommandScope.Change(context.Current, workspace, requireEnabled: true, _ =>
            {
                var removed = store.Forget(WorkspaceId.Value, Person?.Value);
                return new PlayersMetForgotten(clock.GetUtcNow(), removed);
            });
}

/// <summary>The local encounter row selected when forgetting a player's history.</summary>
/// <param name="Value">The row id from the private history store.</param>
public record PlayerPersonId(long Value) : ConceptAs<long>(Value);

// Use Arc's original strict Int64 parsing so no non-integer value can be converted into a different row id.
internal sealed class PlayerPersonIdJsonConverter : JsonConverter<PlayerPersonId>
{
    public override PlayerPersonId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        new(reader.GetInt64());

    public override void Write(Utf8JsonWriter writer, PlayerPersonId value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value.Value);
}
