using System.Text;
using System.Text.Json;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.EventSequences;
using ForeverAtlas.Settings.MacroLibrary;
using ForeverAtlas.Settings.MacroLibrary.Backup;
using ForeverAtlas.Settings.MacroLibrary.Reporting;
using ForeverAtlas.Settings.MacroLibrary.Viewing;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan.given;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Settings.MacroLibrary.Backup.for_MacroLibrarySection;

public class when_round_tripping_macro_versions : an_exported_workspace
{
    [Theory]
    [InlineData(BackupAudience.PrivateExport)]
    [InlineData(BackupAudience.StoredBackup)]
    public async Task should_restore_retained_versions_in_order_and_remap_character_sources(BackupAudience audience)
    {
        var source = WorkspaceId.New();
        var accountKey = new MacroSourceKey(Guid.NewGuid(), true);
        var characterKey = new MacroSourceKey(OldBankerId, false);
        var firstAccount = new MacroLibraryVersion(ObservedAt, new string('a', 64), MacroCacheStatus.Readable, [new(1, "Travel", "inv_icon", "/cast Hearthstone")]);
        var lastAccount = new MacroLibraryVersion(ObservedAt.AddHours(1), new string('b', 64), MacroCacheStatus.Unreadable, []);
        var characterVersions = Enumerable.Range(1, 12).Select(day => firstAccount with
        {
            ModifiedAt = ObservedAt.AddDays(day),
            ContentHash = day.ToString("x64", System.Globalization.CultureInfo.InvariantCulture),
        }).ToArray();
        using var events = new EventScenario();
        await events.Given.ForEventSource(source).Events([
            new WorkspaceCreated(new("Local"), false), new MacroLibraryObserved(accountKey, firstAccount),
            new MacroLibraryObserved(accountKey, lastAccount), .. characterVersions.Select(version => new MacroLibraryObserved(characterKey, version))]);
        var section = new MacroLibrarySection(events.ReadModels);
        var capture = new BackupCaptureContext(source, [new(OldBankerId, false)], new HashSet<Guid> { OldBankerId }, audience, false, Options);
        var backup = await section.Capture(capture, TestContext.Current.CancellationToken);
        var export = _export with { FeatureSections = new(_export.FeatureSections, StringComparer.OrdinalIgnoreCase) { [section.Name] = backup!.Value } };

        Plan(Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(export, Options)));

        _refusal.ShouldBeNull();
        var restored = RecordedFor<MacroLibraryObserved>();
        restored.All(entry => entry.EventSourceId == (EventSourceId)_plan!.WorkspaceId).ShouldBeTrue();
        var observed = restored.Select(entry => (MacroLibraryObserved)entry.Event).ToArray();
        observed.Where(entry => entry.Source == accountKey).Select(entry => (entry.Version.Status, entry.Version.ContentHash)).ShouldEqual([
            (MacroCacheStatus.Readable, firstAccount.ContentHash), (MacroCacheStatus.Unreadable, lastAccount.ContentHash)]);
        observed.Where(entry => entry.Source == new MacroSourceKey(NewBankerId.Value, false)).Select(entry => entry.Version.ModifiedAt)
            .ShouldEqual(characterVersions.Skip(2).Select(version => version.ModifiedAt));
        observed.First(entry => entry.Source == accountKey).Version.Macros.Single().Body.ShouldEqual("/cast Hearthstone");
        Section(section.Name).Restored.ShouldEqual(12);
    }

    [Fact]
    public void should_refuse_a_backup_with_duplicate_adjacent_hashes()
    {
        var version = new MacroLibraryVersion(ObservedAt, new string('a', 64), MacroCacheStatus.Readable, []);
        var history = new MacroSourceHistory(new(Guid.NewGuid(), true), [version, version]);
        var export = _export with { FeatureSections = new(_export.FeatureSections, StringComparer.OrdinalIgnoreCase)
        {
            ["macroLibrary"] = JsonSerializer.SerializeToElement(new[] { history }, Options),
        } };
        var content = Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(export, Options));

        var read = WorkspaceImportFile.Read(content, Options, out var refusal, BackupOwnerCatalog.Owners());

        read.ShouldBeNull();
        refusal.ShouldNotBeNull();
    }
}
