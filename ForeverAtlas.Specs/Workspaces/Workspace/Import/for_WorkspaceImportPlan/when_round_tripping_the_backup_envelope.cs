using System.Text;
using System.Text.Json.Nodes;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.Backup;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

/// <summary>The envelope around the sections: the real Leveling section next to legacy typed data, with a recording section standing in for
/// what the builder hands every discovered section.</summary>
public class when_round_tripping_the_backup_envelope : given.an_exported_workspace
{
    readonly WorkspaceId _source = WorkspaceId.New();
    readonly given.a_recording_backup_section _recording = new("recordedSection");
    JsonObject _backup = null!;
    WorkspaceImportDocument _document = null!;
    WorkspaceImportPlan? _again;
    WorkspaceImportPlan? _merged;
    BackupRestoreContext? _newContext;
    BackupRestoreContext? _mergeContext;
    string? _mergeRefusal;
    string? _budgetBefore;
    string? _budgetOver;

    async Task Because()
    {
        var account = _export.AccountExports.Single();
        var characters = account.Characters.Select(character => character.SourceCharacterKey == BankerKey
            ? character with { SourceCharacterKey = new(OldBankerId.ToString("N")) }
            : character).ToArray();
        _export = _export with
        {
            AccountExports = [account with { Characters = characters }],
            CharacterIdentities = [new(OldBankerId, Alias, new(OldBankerId.ToString("N")))]
        };
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<LevelingTargetBook>(_source.Value).Returns(Task.FromResult<LevelingTargetBook>(
            new(_source, [new LevelingTarget(new(OldBankerId), new(40), new(new DateOnly(2031, 5, 31)))])));
        var leveling = new LevelingTargetsSection(models);
        if (await leveling.Capture(new(_source, [new(OldBankerId, false)], new HashSet<Guid> { OldBankerId }, BackupAudience.StoredBackup, false, Options),
                TestContext.Current.CancellationToken) is { } value)
            _export.FeatureSections.Add(leveling.Name, value);
        _export.FeatureSections.Add(_recording.Name, System.Text.Json.JsonSerializer.SerializeToElement(new[] { 1 }));

        var file = JsonNode.Parse(Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(_export, Options)))!.AsObject();
        file["futureSection"] = new JsonArray(1);
        var content = file.ToJsonString();
        _backup = JsonNode.Parse(content)!.AsObject();

        _document = WorkspaceImportFile.Read(content, Options, out _refusal, BackupOwnerCatalog.With([leveling, _recording]))!;
        _plan = WorkspaceImportPlan.Build(_document, "Restored", out _refusal);
        _newContext = _recording.Context;
        _budgetBefore = _recording.BudgetBefore;
        _budgetOver = _recording.BudgetOver;
        _again = WorkspaceImportPlan.Build(_document, "Restored", out _);

        // A merge adds the file's salt to every old id a section derives, and holds the destination's characters.
        var seed = new WorkspaceMergeSeed(WorkspaceId.New(), "salt-", new Dictionary<(string, string), CharacterId>(), [], [],
            false);
        // This merge selects the section, not the identity row that made the character available to the full restore.
        var selected = _document.Export with { CharacterIdentities = [] };
        _merged = WorkspaceImportPlan.BuildInto(selected, seed, out _mergeRefusal, null, _document.Translators, json: _document.Json);
        _mergeContext = _recording.Context;
    }

    [Fact]
    public void should_plan_the_file_and_report_the_unknown_section_without_applying_it()
    {
        _plan.ShouldNotBeNull();
        _plan!.UnknownSections.ShouldContainOnly("futureSection");
    }

    [Fact]
    public void should_plan_alike_every_time_the_same_file_is_planned() =>
        _again!.Events.Count.ShouldEqual(_plan!.Events.Count);

    [Fact]
    public void should_restore_the_leveling_target_next_to_the_legacy_sections() =>
        Recorded<ForeverAtlas.Progression.Leveling.TargetSetting.LevelingTargetSet>().Count().ShouldEqual(1);

    [Fact]
    public void should_give_a_discovered_section_the_old_id_unsalted_in_a_new_import_and_salted_in_a_merge()
    {
        _mergeRefusal.ShouldBeNull();
        _newContext!.Old(OldBankerId).ShouldEqual(OldBankerId.ToString("N"));
        _mergeContext!.IsMerge.ShouldBeTrue();
        _mergeContext.Old(OldBankerId).ShouldEqual("salt-" + OldBankerId.ToString("N"));
    }

    [Fact]
    public void should_not_hold_a_character_the_merge_does_not_enter_for_a_discovered_section() =>
        _mergeContext!.Character(OldBankerId).ShouldBeNull();

    [Fact]
    public void should_resolve_a_character_by_its_file_key_though_the_merge_does_not_enter_it() =>
        _mergeContext!.RawCharacter(OldBankerId).ShouldNotBeNull();

    [Fact]
    public void should_let_a_discovered_section_check_the_event_budget_against_the_events_planned_so_far()
    {
        _budgetBefore.ShouldBeNull();
        _budgetOver.ShouldNotBeNull();
    }

    [Fact]
    public void should_restore_with_the_options_the_reader_bound_with() =>
        ReferenceEquals(_newContext!.Json, _recording.BoundWith).ShouldBeTrue();
}
