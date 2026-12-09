using System.Text;
using System.Text.Json;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using Cratis.Types;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Advisor.Mcp.Proposals;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.SettingGroup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces.Workspace.Import.Merging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Specs.Market.Watchlist.Backup.for_WatchlistSection;

public class when_a_competing_group_write_lands_before_commit : Specification
{
    readonly CommandScenario<MergeWorkspaceExport> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly SqliteConnection _connection = new("Data Source=:memory:");
    DestinationRoster _roster = null!;
    MergeWorkspaceExport _command = null!;
    CommandResult _result = null!;

    void Establish()
    {
        _connection.Open();
        _roster = new(_connection);
        _roster.Database.EnsureCreated();
        _scenario.Services.AddSingleton<ForeverAtlasDbContext>(_roster);
        _scenario.Services.AddSingleton(TimeProvider.System);
        _scenario.Services.AddSingleton(new MarketProviderRegistry([]));
        _scenario.Services.AddScoped<IInstancesOf<IWorkspaceBackupSection>>(services =>
            new KnownInstancesOf<IWorkspaceBackupSection>(BackupOwnerCatalog.Owners(services)));
        _scenario.Services.AddSingleton<IOptions<JsonOptions>>(Options.Create(BackupJson.Mvc));
        var json = BackupJson.Mvc;
        _scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Personal"), false));
        // The preview saw no groups; a group is written after it, so the merge decided on a snapshot that no longer holds.
        _scenario.AppendConcurrently(WatchlistGroupsId.For(_workspace), new WatchlistGroupChanged(_workspace, Guid.NewGuid(), "Materials"));

        var groupId = Guid.NewGuid();
        var addedAt = new DateTimeOffset(2031, 5, 4, 0, 0, 0, TimeSpan.Zero);
        var item = new WatchlistEntryExport("eu/forever/alliance", 13463, null, null, addedAt) { Organization = new([groupId], ["Herbs"]) };
        var export = new WorkspaceExport(WorkspaceImportFile.NewestSchemaVersion, false, []);
        export.FeatureSections.Add(WorkspaceImportSections.Watchlist, JsonSerializer.SerializeToElement(new[] { item }, json.JsonSerializerOptions));
        export.FeatureSections.Add(WorkspaceImportSections.WatchlistGroups,
            JsonSerializer.SerializeToElement(new[] { new WatchlistGroup(groupId, "Herbs") }, json.JsonSerializerOptions));
        var content = Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(export, json.JsonSerializerOptions));
        _command = new(_workspace, content,
            [new(WorkspaceImportSections.WatchlistGroups, WorkspaceMergeChoice.AddNew), new(WorkspaceImportSections.Watchlist, WorkspaceMergeChoice.AddNew)]);
    }

    async Task Because() => _result = await _scenario.Execute(_command, TestContext.Current.CancellationToken);

    [Fact]
    public void should_refuse_the_merge()
    {
        _result.ExceptionMessages.ShouldBeEmpty();
        _result.ValidationResults.ShouldContain(rule =>
            rule.Reason == ValidationResultReason.ConcurrencyViolation && rule.ReasonDetail == "ReadChanged");
    }

    [Fact]
    public Task should_append_nothing() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy()
    {
        await _scenario.DisposeAsync();
        await _roster.DisposeAsync();
        await _connection.DisposeAsync();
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
