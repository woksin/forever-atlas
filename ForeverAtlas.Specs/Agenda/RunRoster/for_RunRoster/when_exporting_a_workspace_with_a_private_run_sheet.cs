using System.Text;
using Cratis.Chronicle.ReadModels;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.EventSequences;
using Cratis.Types;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Advisor.Mcp.Proposals;
using ForeverAtlas.Agenda.RunRoster;
using ForeverAtlas.Agenda.RunRoster.AddingSlot;
using ForeverAtlas.Agenda.RunRoster.Listing;
using ForeverAtlas.Agenda.RunRoster.Planning;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ListedWorkspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Specs.Agenda.RunRoster.for_RunRoster;

public class when_exporting_a_workspace_with_a_private_run_sheet
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_omit_private_run_details_from_downloads_and_stored_backups(bool stored)
    {
        const string instance = "PrivateInstanceFixture";
        const string sheetNote = "PrivateSheetNoteFixture";
        const string name = "PrivateParticipantFixture";
        const string bring = "PrivateBringNoteFixture";
        var token = TestContext.Current.CancellationToken;
        var workspace = WorkspaceId.New();
        var sheet = new RunSheetId(Guid.NewGuid());
        var run = new RunDetails(new(2026, 2, 1), new(instance), new(sheetNote));
        var slot = new RunSlot(new(Guid.NewGuid()), new(RunRole.Tank, new(name), RunSlotStatus.Confirmed, new(bring)));
        using var events = new EventScenario();
        await events.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false),
            new RunPlanned(workspace, sheet, run), new RunSlotAdded(workspace, sheet, slot.Id, slot.Details));
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<ListedWorkspace>(workspace.Value).Returns(Task.FromResult<ListedWorkspace?>(new(workspace, new("Home"), false, DateTimeOffset.UnixEpoch)));
        models.GetInstanceById<WorkspaceContents>(workspace.Value).Returns(Task.FromResult<WorkspaceContents?>(new(workspace, false, [], [])));
        models.GetInstanceById<RunRosterBook>(workspace.Value).Returns(Task.FromResult<RunRosterBook?>(new(workspace, [new(sheet, run, [slot])])));
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(token);
        await using var db = new ExportDatabase(connection);
        await db.Database.EnsureCreatedAsync(token);
        // The backup sections use the default GetPage method on the real scenario event log.
        await using var services = new ServiceCollection().AddSingleton(models)
            .AddSingleton(events.EventLog).AddSingleton(Defaults.Instance.EventTypes).BuildServiceProvider();
        var sections = new KnownInstancesOf<IWorkspaceBackupSection>(BackupOwnerCatalog.Owners(services));
        var reader = new WorkspaceExportReader(db, models, TimeProvider.System, BackupJson.Options, sections);

        var result = await reader.ReadAsync(workspace.Value, token, includePrivateJournal: !stored, includeAddonSetupVault: stored);
        var download = Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(result.Export!, BackupJson.Options));

        new[] { instance, sheetNote, name, bring }.Any(value => download.Contains(value, StringComparison.Ordinal)).ShouldBeFalse();
    }

    sealed class ExportDatabase(SqliteConnection connection) : ForeverAtlasDbContext(new DbContextOptionsBuilder<ForeverAtlasDbContext>().UseSqlite(connection).Options)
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
