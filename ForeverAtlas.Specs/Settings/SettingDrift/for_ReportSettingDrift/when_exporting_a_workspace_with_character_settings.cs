using System.Text;
using Cratis.Chronicle.ReadModels;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.EventSequences;
using Cratis.Types;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Advisor.Mcp.Proposals;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Settings.SettingDrift;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Drift = ForeverAtlas.Settings.SettingDrift.SettingDrift;

namespace ForeverAtlas.Specs.Settings.SettingDrift.for_ReportSettingDrift;

public class when_exporting_a_workspace_with_character_settings : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_not_export_observed_values_in_downloads_or_stored_backups(bool stored)
    {
        const string binding = "ACTIONBUTTON12";
        var token = TestContext.Current.CancellationToken;
        var workspace = WorkspaceId.New();
        var at = DateTimeOffset.UnixEpoch;
        var reading = new CharacterSettingReading(Guid.NewGuid(), new(at, 0, [new("SHIFT-F12", binding)]), null);
        using var events = new EventScenario();
        await events.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false), new SettingDriftReported(new([reading])));
        var retained = await events.ReadModels.GetInstanceById<Drift>(workspace.Value);
        retained!.Report.Characters.Single().Bindings!.Entries.Single().Value.ShouldEqual(binding);

        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(token);
        await using var db = new ExportRoster(connection);
        await db.Database.EnsureCreatedAsync(token);
        await using var services = new ServiceCollection().AddSingleton<IReadModels>(events.ReadModels)
            .AddSingleton(events.EventLog).AddSingleton(Defaults.Instance.EventTypes).BuildServiceProvider();
        var sections = new KnownInstancesOf<IWorkspaceBackupSection>(BackupOwnerCatalog.Owners(services));
        var reader = new WorkspaceExportReader(db, events.ReadModels, TimeProvider.System, BackupJson.Options, sections);

        var result = await reader.ReadAsync(workspace.Value, token, includePrivateJournal: !stored, includeAddonSetupVault: stored);
        var download = Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(result.Export!, BackupJson.Options));

        Assert.DoesNotContain(binding, download);
    }

    sealed class ExportRoster(SqliteConnection connection) : ForeverAtlasDbContext(new DbContextOptionsBuilder<ForeverAtlasDbContext>().UseSqlite(connection).Options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Ignore<McpWriteProposal>();
            modelBuilder.ApplyConfiguration(new CharacterDirectoryEntryMap());
            modelBuilder.ApplyConfiguration(new ImportBatchMap());
            base.OnModelCreating(modelBuilder);
        }
    }
}
