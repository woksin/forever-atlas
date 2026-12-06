using Cratis.DependencyInjection;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces.Workspace;
using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Progression.Leveling.Backup;

[Scoped]
public sealed class LevelingTargetsSection(IReadModels models) : IWorkspaceBackupSection
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.Strict };
    public string Name => "levelingTargets";

    public int MaximumEntries => LevelingTarget.MaximumTargets;
    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    public void Validate(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() > MaximumEntries) throw new JsonException();
        var owners = new HashSet<Guid>();
        foreach (var item in value.EnumerateArray())
            if (item.Deserialize<Row>(Json) is not { } row || row.CharacterId == Guid.Empty || !owners.Add(row.CharacterId) ||
                row.Date.Year is < 2020 or > 2100 || !new TargetLevel(row.Level).IsSupported) throw new JsonException();
    }

    public BackupEntry[] Preview(JsonElement value) => value.EnumerateArray().Select(item =>
    {
        var row = item.Deserialize<Row>(Json)!;
        return new BackupEntry(row.CharacterId, string.Empty, FormattableString.Invariant($"{row.Level}:{row.Date:yyyy-MM-dd}"), item);
    }).ToArray();

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public async Task<bool> CanAppendMerge(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents, IDecisionReads reads)
    {
        var additions = events.Where(entry => entry.Event is LevelingTargetSet).Select(entry => Guid.Parse(entry.EventSourceId.Value)).ToHashSet();
        if (additions.Count == 0) return true;
        foreach (var id in additions)
        {
            if ((await reads.Get<CurrentTarget>(id)).Instance is not null) return false;
            var character = (await reads.Get<CharacterDirectoryEntry>(id)).Instance;
            if (character is not null && (character.WorkspaceId != workspace || character.RetiredAt is not null)) return false;
            if (character is null && contents.CharacterIds.Contains(id)) return false;
        }
        if (contents.CharacterIds.Length + additions.Count <= MaximumEntries) return true;
        var total = additions.Count;
        foreach (var id in contents.CharacterIds.Where(id => !additions.Contains(id)))
            if ((await reads.Get<CurrentTarget>(id)).Instance is not null && ++total > MaximumEntries) return false;
        return true;
    }

    public async Task<JsonElement?> Capture(WorkspaceId workspace, IReadOnlySet<Guid> characterIds, CancellationToken cancellationToken)
    {
        var book = await models.GetInstanceById<LevelingTargetBook>(workspace.Value).WaitAsync(cancellationToken);
        var rows = book?.Entries.Where(t => characterIds.Contains(t.CharacterId.Value)).OrderBy(t => t.CharacterId.Value)
            .Select(t => new Row(t.CharacterId.Value, t.Level.Value, t.Date.Value)).ToArray();
        return rows is { Length: > 0 } ? JsonSerializer.SerializeToElement(rows, Json) : null;
    }

    public BackupSectionPlan Restore(JsonElement value, WorkspaceId workspace, Func<Guid, CharacterId?> resolveCharacter)
    {
        Validate(value);
        var destinations = new HashSet<CharacterId>();
        var events = new List<EventForEventSourceId>();
        foreach (var item in value.EnumerateArray())
        {
            var row = item.Deserialize<Row>(Json)!;
            if (resolveCharacter(row.CharacterId) is not { } owner) continue;
            if (!destinations.Add(owner)) throw new JsonException();
            events.Add(new(owner, new LevelingTargetSet(workspace, new(row.Level), new(row.Date))));
        }
        return new(events, value.GetArrayLength() - events.Count, "levelingTargetCharacterUnavailable");
    }

    sealed record Row(Guid CharacterId, int Level, DateOnly Date);
}
