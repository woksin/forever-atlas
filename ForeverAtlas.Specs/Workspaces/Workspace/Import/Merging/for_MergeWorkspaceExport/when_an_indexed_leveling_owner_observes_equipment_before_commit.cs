using System.Text;
using System.Text.Json;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using Cratis.Types;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Advisor.Mcp.Proposals;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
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

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.Merging.for_MergeWorkspaceExport;

public class when_an_indexed_leveling_owner_observes_equipment_before_commit : Specification
{
    readonly CommandScenario<MergeWorkspaceExport> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly SqliteConnection _connection = new("Data Source=:memory:");
    DestinationRoster _roster = null!;
    MergeWorkspaceExport _command = null!;
    CommandResult _result = null!;

    async Task Establish()
    {
        var cancellation = TestContext.Current.CancellationToken;
        await _connection.OpenAsync(cancellation);
        _roster = new(_connection);
        await _roster.Database.EnsureCreatedAsync(cancellation);
        _scenario.Services.AddSingleton<ForeverAtlasDbContext>(_roster);
        _scenario.Services.AddSingleton(TimeProvider.System);
        _scenario.Services.AddSingleton(new MarketProviderRegistry([]));
        _scenario.Services.AddScoped<IInstancesOf<IWorkspaceBackupSection>>(services =>
            new KnownInstancesOf<IWorkspaceBackupSection>(BackupOwnerCatalog.Owners(services)));
        _scenario.Services.AddSingleton<IOptions<JsonOptions>>(Options.Create(BackupJson.Mvc));

        AccountAlias alias = "fixture-account";
        SourceCharacterKey key = "fixture-character";
        CharacterName name = "Fixture Mage";
        var at = new DateTimeOffset(2031, 5, 4, 0, 0, 0, TimeSpan.Zero);
        var owner = CharacterId.For(_workspace, alias, key);
        var batch = ImportBatchId.New();
        await using (var seed = new DbContext(new DbContextOptionsBuilder().UseSqlite(_connection).UseModel(_roster.Model).Options))
        {
            seed.Add(new CharacterDirectoryEntry(owner, _workspace, name, "Mage", "Human", 42, null,
                GameRegion.Unknown, GameRuleset.Unknown, at, false));
            await seed.SaveChangesAsync(cancellation);
        }

        _scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Personal"), false), new WorkspaceImportIndexed(batch, [owner.Value]));
        _scenario.Given.ForEventSource(owner).Events(new CharacterObserved(_workspace, batch, alias, key, name,
            "Mage", "Human", 42, null, GameRegion.Unknown, GameRuleset.Unknown, at, false));
        // The target-only merge does not write on the owner's source. Equipment changes the detail, not the directory.
        _scenario.AppendConcurrently(owner, new EquipmentObserved(ImportBatchId.New(), SectionCompleteness.Partial, at.AddMinutes(1), [], [1]));

        var fileOwner = Guid.NewGuid();
        var export = new WorkspaceExport(WorkspaceImportFile.NewestSchemaVersion, false,
            [new(1, "fixture-snapshot", "fixture-device", alias, new("test", "1", 1),
                new("Forever", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), at,
                [new(key, name, "Mage", "Human", 42, null, at, new())])],
            CharacterIdentities: [new(fileOwner, alias, key)]);
        export.FeatureSections.Add("levelingTargets", JsonSerializer.SerializeToElement(new[]
        {
            new { characterId = fileOwner, level = 60, date = new DateOnly(2031, 5, 31) }
        }));
        var content = Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(export, BackupJson.Options));
        _command = new(_workspace, content, [new("levelingTargets", WorkspaceMergeChoice.AddNew)]);
    }

    async Task Because() => _result = await _scenario.Execute(_command, TestContext.Current.CancellationToken);

    [Fact]
    public void should_refuse_the_merge_as_a_changed_read()
    {
        _result.ExceptionMessages.ShouldBeEmpty();
        _result.ValidationResults.ShouldContain(rule =>
            rule.Reason == ValidationResultReason.ConcurrencyViolation && rule.ReasonDetail == "ReadChanged");
    }

    [Fact]
    public Task should_append_neither_the_leveling_target_nor_the_merge_ledger_event() => _scenario.ShouldNotHaveAppendedEvents();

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
