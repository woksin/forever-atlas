using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Progression.Leveling.Backup;

public sealed class LevelingTargetsSection(IReadModels models) : IWorkspaceBackupSection
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.Strict };
    public string Name => "levelingTargets";

    public async Task<JsonElement?> Capture(WorkspaceId workspace, IReadOnlySet<Guid> characterIds, CancellationToken cancellationToken)
    {
        var book = await models.GetInstanceById<LevelingTargetBook>(workspace.Value).WaitAsync(cancellationToken);
        var rows = book?.Entries.Where(t => characterIds.Contains(t.CharacterId.Value)).OrderBy(t => t.CharacterId.Value)
            .Select(t => new Row(t.CharacterId.Value, t.Level.Value, t.Date.Value)).ToArray();
        return rows is { Length: > 0 } ? JsonSerializer.SerializeToElement(rows, Json) : null;
    }

    public BackupSectionPlan Restore(JsonElement value, WorkspaceId workspace, Func<Guid, CharacterId?> resolveCharacter)
    {
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() > LevelingTarget.MaximumTargets) throw new JsonException();
        var sources = new HashSet<Guid>();
        var destinations = new HashSet<CharacterId>();
        var events = new List<EventForEventSourceId>();
        foreach (var item in value.EnumerateArray())
        {
            if (item.Deserialize<Row>(Json) is not { } row || row.CharacterId == Guid.Empty || !sources.Add(row.CharacterId) ||
                row.Date.Year is < 2020 or > 2100 || !new TargetLevel(row.Level).IsSupported) throw new JsonException();
            if (resolveCharacter(row.CharacterId) is not { } owner) continue;
            if (!destinations.Add(owner)) throw new JsonException();
            events.Add(new(owner, new LevelingTargetSet(workspace, new(row.Level), new(row.Date))));
        }
        return new(events, sources.Count - events.Count, "levelingTargetCharacterUnavailable");
    }

    sealed record Row(Guid CharacterId, int Level, DateOnly Date);
}
