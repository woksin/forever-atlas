using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.EntityFrameworkCore.Concepts;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import.Upload;
using ForeverAtlas.Workspaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_PreviewSavedVariables;

public class when_previewing_an_already_imported_batch : Specification
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CommandScenario<PreviewSavedVariables> _scenario = new();
    readonly SqliteConnection _connection = new("Data Source=:memory:");
    ForeverAtlasDbContext _db = null!;
    CommandResult _result = null!;

    async Task Establish()
    {
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ForeverAtlasDbContext>().UseSqlite(_connection).AddConceptAsSupport().Options;
        _db = new(options);
        await _db.Database.EnsureCreatedAsync();
        _scenario.Services.AddSingleton(_db);
        var timestamp = new DateTimeOffset(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
        await _db.Database.ExecuteSqlAsync($"""
            INSERT INTO ImportBatches
                (Id, WorkspaceId, BatchKey, SourceName, SourceVersion, ExportGeneration, ExportedAt, ImportedAt, CharacterCount, IsDemo)
            VALUES ({Guid.NewGuid()}, {_workspace.Value}, {"addon:fixture-device-01:7"}, {"forever-atlas-addon"}, {"0.1.0"},
                {7}, {timestamp}, {timestamp}, {2}, {false})
            """);
    }

    async Task Because()
    {
        var content = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "savedvariables", "ForeverAtlas.v1.lua"));
        _result = await _scenario.Execute(new(_workspace, content));
    }

    async Task Destroy()
    {
        _scenario.Dispose();
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public void should_return_a_successful_preview() => _result.ShouldBeSuccessful();

    [Fact]
    public void should_flag_the_batch_as_already_imported() => ((ImportPreview)_result.ResponsePayload!).AlreadyImported.ShouldBeTrue();

    [Fact]
    public void should_show_the_two_characters() => ((ImportPreview)_result.ResponsePayload!).Characters.Count().ShouldEqual(2);

    [Fact]
    public Task should_not_append_events() => _scenario.ShouldNotHaveAppendedEvents();
}
