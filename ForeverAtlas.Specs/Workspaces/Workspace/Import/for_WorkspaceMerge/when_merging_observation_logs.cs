using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Farming.LootLog;
using ForeverAtlas.Farming.LootLog.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceMerge;

public class when_merging_observation_logs
{
    static readonly DateTimeOffset _at = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void should_append_only_new_observations_when_both_sections_are_selected()
    {
        var workspace = WorkspaceId.New();
        var held = new WorkspaceExport(2, false, [Page([Timer("held")], [Window("held")])]);
        var incoming = new WorkspaceExport(2, false, [Page([Timer("held"), Timer("new")], [Window("held"), Window("new")])]);
        var merge = Merge(workspace, held, incoming);

        var plan = merge.Plan(Choices(), null, out _)!;

        plan.Events.Select(row => row.Event).OfType<WorldBuffTimersObserved>().Single().Events.Single().RecordId.ShouldEqual("new");
        plan.Events.Select(row => row.Event).OfType<LootWindowObserved>().Single().Observation.RecordId.ShouldEqual("new");
    }

    [Fact]
    public void should_refuse_to_evict_a_held_timer()
    {
        var workspace = WorkspaceId.New();
        var retained = Enumerable.Range(0, ExportedWorldBuffTimers.MaximumEvents).Select(index => Timer($"held-{index}")).ToArray();
        var merge = Merge(workspace, new(2, false, [Page(retained, [])]), new(2, false, [Page([Timer("new")], [])]));
        var choices = new Dictionary<string, WorkspaceMergeChoice> { [WorkspaceImportSections.WorldBuffTimers] = WorkspaceMergeChoice.AddNew };

        merge.Read(choices, null).Sections.Single(section => section.Section == WorkspaceImportSections.WorldBuffTimers)
            .OverLimit.ShouldBeTrue();
        merge.Plan(choices, null, out _).ShouldBeNull();
    }

    [Fact]
    public void should_record_an_incoming_alias_observation_on_the_kept_character()
    {
        var workspace = WorkspaceId.New();
        var page = Page([], []);
        var alias = new ExportedCharacter("alias-key", "Alias", "Mage", "Human", 35, "Alliance", _at, new());
        var aliasId = CharacterId.For(workspace, page.AccountAlias, alias.SourceCharacterKey);
        var keptId = CharacterId.For(workspace, page.AccountAlias, new("kept-key"));
        var contents = new WorkspaceContents(workspace, false, [aliasId.Value, keptId.Value], [],
            IdentityRoutes: [new CharacterIdentityRoute(aliasId.Value, keptId.Value)]);
        var incoming = new WorkspaceExport(2, false, [page with { Characters = [alias] }]);
        var merge = new WorkspaceMerge(workspace, new(incoming, [], "fixture-fingerprint"), new(2, false, []), contents, null, null,
            new JsonSerializerOptions(JsonSerializerDefaults.Web), FarmSessionBackupKeys.Empty, new Dictionary<CharacterId, string?>());
        var choices = new Dictionary<string, WorkspaceMergeChoice> { [WorkspaceImportSections.Characters] = WorkspaceMergeChoice.Import };

        var observation = merge.Plan(choices, null, out _)!.Events.Single(row => row.Event is CharacterObserved);

        observation.EventSourceId.Value.ShouldEqual(keptId.Value.ToString());
    }

    static WorkspaceMerge Merge(WorkspaceId workspace, WorkspaceExport held, WorkspaceExport incoming) =>
        new(workspace, new(incoming, [], "fixture-fingerprint"), held, new WorkspaceContents(workspace, false, [], []), null, null,
            new JsonSerializerOptions(JsonSerializerDefaults.Web), FarmSessionBackupKeys.Empty, new Dictionary<CharacterId, string?>());

    static Dictionary<string, WorkspaceMergeChoice> Choices() => new()
    {
        [WorkspaceImportSections.WorldBuffTimers] = WorkspaceMergeChoice.AddNew,
        [WorkspaceImportSections.LootLog] = WorkspaceMergeChoice.AddNew
    };

    static AccountExport Page(ObservedWorldBuffTimer[] timers, LootWindowObservation[] loot) =>
        new(1, "fixture-account", "forever-atlas-addon", "fixture", new("forever-atlas-addon", "1", 1),
            new("Forever", GameRegion.Unknown, GameRuleset.Unknown, new("1")), _at, [],
            WorldBuffTimers: timers.Length == 0 ? null : new(timers), LootLog: loot.Length == 0 ? null : new(1, loot));

    static ObservedWorldBuffTimer Timer(string id) => new(id, KnownWorldBuffs.Rend, "drop", _at);

    static LootWindowObservation Window(string id) => new(id, _at, 1, true, [new("Creature", 2, null, [new(3, 1)])]);
}
