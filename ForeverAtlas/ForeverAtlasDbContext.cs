namespace ForeverAtlas;

/// <summary>
/// The read-only context the application reads its read models through.
/// </summary>
public class ForeverAtlasDbContext(DbContextOptions<ForeverAtlasDbContext> options) : ReadOnlyDbContext(options)
{
}
