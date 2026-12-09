using System.Text;
using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Types;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Advisor.Mcp.Proposals;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Farming.Places.Saving;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces.Workspace.Import.Merging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.Merging.for_MergeWorkspaceExport;

public class when_merging_with_read_protection_capped : Specification
{
    [Theory]
    [InlineData("Off", WorkspaceMergeChoice.AddNew)]
    [InlineData("Measure", WorkspaceMergeChoice.AddNew)]
    [InlineData("Off", WorkspaceMergeChoice.Skip)]
    [InlineData("Measure", WorkspaceMergeChoice.Skip)]
    public async Task should_require_protection_only_when_adding_watchlist_entries(string maximumMode, WorkspaceMergeChoice choice)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken);
        await using var roster = new DestinationRoster(connection);
        await roster.Database.EnsureCreatedAsync(cancellationToken);
        await using var scenario = new CommandScenario<MergeWorkspaceExport>();
        scenario.Services.AddSingleton<ForeverAtlasDbContext>(roster);
        scenario.Services.AddSingleton(TimeProvider.System);
        scenario.Services.AddSingleton(new MarketProviderRegistry([]));
        scenario.Services.AddScoped<IInstancesOf<IWorkspaceBackupSection>>(services =>
            new KnownInstancesOf<IWorkspaceBackupSection>(BackupOwnerCatalog.Owners(services)));
        scenario.Services.AddSingleton<IOptions<JsonOptions>>(Options.Create(BackupJson.Mvc));
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode }).Build());
        var workspace = WorkspaceId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        var item = new WatchlistEntryExport("eu/forever/alliance", 13463, null, null, new(2031, 5, 4, 0, 0, 0, TimeSpan.Zero))
        {
            Organization = new([], ["Herbs"])
        };
        var export = new WorkspaceExport(WorkspaceImportFile.NewestSchemaVersion, false, []);
        export.FeatureSections.Add(WorkspaceImportSections.Watchlist, JsonSerializer.SerializeToElement(new[] { item }, BackupJson.Options));
        const string note = "Rare spawn";
        var notes = JsonSerializer.SerializeToElement(new[]
        {
            new { id = Guid.NewGuid(), details = new { zone = "Elwynn Forest", note }, savedAt = item.AddedAt }
        }, BackupJson.Options);
        export.FeatureSections.Add(WorkspaceImportSections.PlaceNotes, notes);
        var content = Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(export, BackupJson.Options));
        var command = new MergeWorkspaceExport(workspace, content,
            [new(WorkspaceImportSections.Watchlist, choice), new(WorkspaceImportSections.PlaceNotes, WorkspaceMergeChoice.AddNew)]);

        var result = await scenario.Execute(command, cancellationToken);

        if (choice == WorkspaceMergeChoice.AddNew)
        {
            // The pinned pipeline exposes the captured exception through its message, not its type.
            result.ExceptionMessages.ShouldContain(new ProtectedDecisionReadRequiresProtectedCommand().Message);
            result.IsRetryable.ShouldBeFalse();
            await scenario.ShouldNotHaveAppendedEvents();
        }
        else
        {
            result.ShouldBeSuccessful();
            await scenario.ShouldHaveAppendedEvent<MergeWorkspaceExport, PlaceNoteSaved>(workspace, saved => saved.Details.Note.Value == note);
        }
    }

    sealed class DestinationRoster(SqliteConnection connection)
        : ForeverAtlasDbContext(new DbContextOptionsBuilder<ForeverAtlasDbContext>().UseSqlite(connection).Options)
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
