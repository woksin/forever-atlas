namespace ForeverAtlas.Content.Impact;

/// <summary>
/// The relations the impact graph walks: which subject a change in another subject touches.
/// Implemented by a fixture today; the game catalog (M7) replaces it without changing the graph.
/// </summary>
public interface IContentImpactCatalog
{
    /// <summary>Gets a value indicating whether the relations are synthetic fixture data.</summary>
    bool IsFixture { get; }

    /// <summary>Gets a short label naming where the relations come from.</summary>
    string SourceLabel { get; }

    /// <summary>
    /// Gets the subjects directly touched by a change in the given subject.
    /// </summary>
    /// <param name="subject">The subject that changes.</param>
    /// <returns>Outgoing relations; empty when the catalog does not know the subject.</returns>
    IEnumerable<ContentImpactRelation> RelationsFrom(ContentSubject subject);

    /// <summary>
    /// Gets a display name for a subject.
    /// </summary>
    /// <param name="subject">The subject to name.</param>
    /// <returns>The name, or null when the catalog does not know the subject.</returns>
    string? NameOf(ContentSubject subject);
}
