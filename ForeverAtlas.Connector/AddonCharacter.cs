using System.Text;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Connector;

/// <summary>A character in the player's own ForeverAtlas.lua. The key is private: never print, log or serialize it.</summary>
internal sealed class AddonCharacter(Guid id, string name, string key)
{
    const string FileName = "ForeverAtlas.lua";

    /// <summary>The id the app derives for this character when it imports the file, before any confirmed link.</summary>
    internal Guid Id { get; } = id;
    internal string Name { get; } = name;

    /// <summary>The raw key of the addon's characters table, which the exports compare by digest.</summary>
    [JsonIgnore]
    internal string Key { get; } = key;

    public override string ToString() => $"{Name} ({Id:D})";

    /// <summary>
    /// Every character in the configured ForeverAtlas.lua sources, once per id. Characters that share a name stay
    /// separate. An unreadable file fails the whole reading, because leaving it out could hide a second character with the same name.
    /// </summary>
    internal static async Task<AddonCharacter[]> ReadConfigured(ConnectorSettings settings, CancellationToken cancellationToken)
    {
        var characters = new List<AddonCharacter>();
        foreach (var path in settings.Sources.Select(settings.SourcePath).Where(path => LocalFiles.PathComparer.Equals(Path.GetFileName(path), FileName)))
        {
            var snapshot = await Synchronization.Snapshot(path, cancellationToken);
            characters.AddRange(Read(settings.WorkspaceId, snapshot.Text));
        }

        return [.. characters.DistinctBy(character => character.Id)];
    }

    internal static AddonCharacter[] Read(Guid workspaceId, string content)
    {
        if (LuaDataParser.Parse(content, LuaParseLimits.Default).Values?.GetValueOrDefault("ForeverAtlasDB") is not LuaTable root ||
            Text(root, "accountToken") is not { } account ||
            !root.TryGetField("characters", out var value) || value is not LuaTable characters)
            throw new InvalidDataException("A configured ForeverAtlas.lua file has no readable character list.");

        return [.. characters.Entries.Select(entry => From(workspaceId, account, entry)).OfType<AddonCharacter>().DistinctBy(character => character.Id)];
    }

    static AddonCharacter? From(Guid workspaceId, string account, KeyValuePair<LuaValue, LuaValue> entry) =>
        entry is { Key: LuaString { Value: var key }, Value: LuaTable fields } && !string.IsNullOrWhiteSpace(key) &&
        Text(fields, "name") is { } name && !name.Any(char.IsControl)
            ? new(IdFor(workspaceId, account, key), name, key)
            : null;

    // Same derivation as CharacterId.For over ForeverAtlasSavedVariablesNormalizer.SourceKeyFor; a spec compares them.
    static Guid IdFor(Guid workspaceId, string account, string key) =>
        ObservationIdentifier.For("character", new WorkspaceId(workspaceId), account, Synchronization.Hash(Encoding.UTF8.GetBytes(key))[..32]);

    static string? Text(LuaTable table, string field) =>
        table.TryGetField(field, out var value) && value is LuaString { Value: var text } && !string.IsNullOrWhiteSpace(text) ? text : null;
}
