using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Groups.Splits;
using ForeverAtlas.Groups.Splits.StartingFromRun;
using ForeverAtlas.Progression.Instances.Recaps;
using ForeverAtlas.Specs.Infrastructure;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Groups.Splits.StartingFromRun;

/// <summary>One workspace with one banker whose recap rows the specs choose.</summary>
sealed class RunSplitScenario
{
    internal readonly InMemoryReadModels Models = new();
    internal readonly WorkspaceId WorkspaceId = WorkspaceId.New();
    internal readonly CharacterId CharacterId = CharacterId.New();

    internal RunSplitScenario(params InstanceRecap[] runs)
    {
        Workspace = new(WorkspaceId, false, [CharacterId.Value], []);
        AddCharacter(CharacterId, WorkspaceId, runs);
    }

    internal WorkspaceContents Workspace { get; }

    internal void AddCharacter(CharacterId id, WorkspaceId workspace, params InstanceRecap[] runs)
    {
        var character = new CharacterDetail(id, workspace, "Fixture Banker", null, null, null, null, GameRegion.Unknown,
            GameRuleset.Unknown, SplitScenario.Time, false, [])
        { InstanceRecaps = new(1, SplitScenario.Time, runs) };
        Models.SetRows(character);
        Models.SetInstance(id.Value, character);
    }

    internal static InstanceRecap Run(string id, int enteredMinutesAgo = 60, bool left = true, params RunLootReceipt[] loot) => new(id, "Dungeon",
        SplitScenario.Time.AddMinutes(-enteredMinutesAgo), left ? SplitScenario.Time : null, null, loot, []);

    internal StartGroupSplitFromRun Command(string runId, params int[] items) =>
        new(WorkspaceId, CharacterId, runId, "Dungeon", "2026-01-17", 5, items);

    internal async Task<(StartedRunSplit? Response, object[] Events, bool Refused)> Start(StartGroupSplitFromRun command, WorkspaceContents? workspace = null)
    {
        var provided = await command.Provide(workspace ?? Workspace, Models, CancellationToken.None);
        if (!provided.TryGetResult(out var preparation)) return (null, [], true);
        var (response, events) = command.Handle(preparation);
        return (response, [.. events.Select(entry => entry.Event)], false);
    }
}
