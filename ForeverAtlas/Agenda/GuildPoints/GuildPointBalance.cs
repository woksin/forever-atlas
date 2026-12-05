using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Agenda.GuildPoints;

public record GuildPointBalance(CharacterId OwnerId, GuildName Guild, [property: JsonRequired] GuildPointKind Kind, GuildPointValue Value)
{
    internal const int MaximumGuildLength = 96;

    internal bool IsValid() => OwnerId is { } owner && owner.Value != Guid.Empty &&
        Guild?.Value?.Trim() is { Length: > 0 and <= MaximumGuildLength } name && !name.Any(char.IsControl) &&
        Enum.IsDefined(Kind) && Value is { Value: >= -1_000_000_000m and <= 1_000_000_000m } && decimal.Round(Value.Value, 4) == Value.Value;

    internal GuildPointBalance Normalized() => this with { Guild = new(Guild.Value.Trim()) };

    internal string GuildKey() => Guild.Value.Trim().ToUpperInvariant();

    internal (CharacterId Owner, string Guild, GuildPointKind Kind) AccountKey() => (OwnerId, GuildKey(), Kind);
}
