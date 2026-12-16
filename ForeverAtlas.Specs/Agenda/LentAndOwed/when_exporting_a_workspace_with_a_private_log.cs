using System.Text;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.ReadModels;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.EventSequences;
using Cratis.Types;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Advisor.Mcp.Proposals;
using ForeverAtlas.Agenda.LentAndOwed;
using ForeverAtlas.Agenda.LentAndOwed.Listing;
using ForeverAtlas.Agenda.LentAndOwed.Recording;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ListedWorkspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Specs.Agenda.LentAndOwed;

public class when_exporting_a_workspace_with_a_private_log
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_exclude_the_log_from_downloads_and_stored_backups(bool stored)
    {
        const string name = "PrivateCounterpartyFixture";
        const string note = "PrivateLoanNoteFixture";
        var token = TestContext.Current.CancellationToken;
        var workspace = WorkspaceId.New();
        var at = DateTimeOffset.UnixEpoch;
        var terms = new LentAndOwedTerms(LoanDirection.Lent, new(name), LoanKind.Gold, new(20), null, null, null, null, null, new(note));
        var book = LentAndOwedBook.Reduce(new LentAndOwedRecorded(workspace, new(Guid.NewGuid()), terms), null,
            EventContext.EmptyWithEventSourceId(workspace) with { Occurred = at });
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<ListedWorkspace>(workspace.Value).Returns(Task.FromResult<ListedWorkspace?>(new(workspace, new("Home"), false, at)));
        models.GetInstanceById<WorkspaceContents>(workspace.Value).Returns(Task.FromResult<WorkspaceContents?>(new(workspace, false, [], [])));
        models.GetInstanceById<LentAndOwedBook>(workspace.Value).Returns(Task.FromResult<LentAndOwedBook?>(book));
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(token);
        await using var db = new ExportRoster(connection);
        await db.Database.EnsureCreatedAsync(token);
        // Backup sections page the event log through a default interface method, which a substitute cannot serve.
        using var events = new EventScenario();
        await using var services = new ServiceCollection().AddSingleton(models)
            .AddSingleton(events.EventLog).AddSingleton(Defaults.Instance.EventTypes).BuildServiceProvider();
        var sections = new KnownInstancesOf<IWorkspaceBackupSection>(BackupOwnerCatalog.Owners(services));
        var reader = new WorkspaceExportReader(db, models, TimeProvider.System, BackupJson.Options, sections);

        var result = await reader.ReadAsync(workspace.Value, token, includePrivateJournal: !stored, includeAddonSetupVault: stored);
        var download = Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(result.Export!, BackupJson.Options));

        Assert.DoesNotContain(name, download);
        Assert.DoesNotContain(note, download);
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
