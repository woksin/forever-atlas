using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Advisor.Mcp.Proposals;
using ForeverAtlas.Characters.Roster.Directory;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ForeverAtlas.Specs.Advisor.Security.for_advisor_gateway.given;

internal sealed class AdvisorRoster : ForeverAtlasDbContext
{
    readonly SqliteConnection _connection;

    AdvisorRoster(SqliteConnection connection) : base(new DbContextOptionsBuilder<ForeverAtlasDbContext>().UseSqlite(connection).Options) =>
        _connection = connection;

    public static AdvisorRoster With(CharacterDirectoryEntry[] characters, ImportBatch[]? imports = null)
    {
        var database = new AdvisorRoster(new SqliteConnection("Data Source=:memory:"));
        database._connection.Open();
        database.Database.EnsureCreated();
        database.CharacterDirectory.AddRange(characters);
        database.ImportBatches.AddRange(imports ?? []);
        database.SaveChanges(acceptAllChangesOnSuccess: true);
        database.ChangeTracker.Clear();
        return database;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Ignore<McpWriteProposal>();
        modelBuilder.ApplyConfiguration(new CharacterDirectoryEntryMap());
        modelBuilder.ApplyConfiguration(new ImportBatchMap());
        base.OnModelCreating(modelBuilder);
    }

    public override void Dispose()
    {
        base.Dispose();
        _connection.Dispose();
    }
}
