using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Advisor.Mcp.Proposals;
using ForeverAtlas.Characters.Roster.Directory;

namespace ForeverAtlas;

/// <summary>
/// The read-only context the application reads its read models through.
/// </summary>
public class ForeverAtlasDbContext(DbContextOptions<ForeverAtlasDbContext> options) : ReadOnlyDbContext(options)
{
    public DbSet<CharacterDirectoryEntry> CharacterDirectory => Set<CharacterDirectoryEntry>();

    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();

    public DbSet<McpWriteProposal> McpWriteProposals => Set<McpWriteProposal>();
}
