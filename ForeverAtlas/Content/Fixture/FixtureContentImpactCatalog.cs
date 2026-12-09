using ForeverAtlas.Content.Impact;

namespace ForeverAtlas.Content.Fixture;

/// <summary>
/// Relation catalog over the synthetic fixture subjects. It knows nothing about the real game.
/// </summary>
public class FixtureContentImpactCatalog : IContentImpactCatalog
{
    static readonly ILookup<ContentSubject, ContentImpactRelation> _relations = ContentFixture.Relations.ToLookup(relation => relation.From);

    /// <inheritdoc/>
    public bool IsFixture => true;

    /// <inheritdoc/>
    public string SourceLabel => "Fixture catalog (synthetic relations, not game data)";

    /// <inheritdoc/>
    public IEnumerable<ContentImpactRelation> RelationsFrom(ContentSubject subject) => _relations[subject];

    /// <inheritdoc/>
    public string? NameOf(ContentSubject subject) => ContentFixture.Names.GetValueOrDefault(subject);
}
