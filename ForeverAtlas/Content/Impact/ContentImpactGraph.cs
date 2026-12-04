namespace ForeverAtlas.Content.Impact;

/// <summary>
/// A subject reached from a fact, with the number of relations walked to reach it. Distance 0 is named by the fact itself.
/// </summary>
public record ImpactedSubject(ContentSubject Subject, int Distance);

/// <summary>
/// Walks catalog relations outward from the subjects a fact names. Pure: same fact and catalog, same graph.
/// </summary>
public static class ContentImpactGraph
{
    /// <summary>Relations further away than this are not followed; the link to the fact becomes too weak to act on.</summary>
    public const int MaxDistance = 3;

    public static (IReadOnlyList<ImpactedSubject> Subjects, IReadOnlyList<ContentImpactRelation> Relations) Walk(
        IEnumerable<ContentSubject> roots,
        IContentImpactCatalog catalog)
    {
        var distances = new Dictionary<ContentSubject, int>();
        var order = new List<ImpactedSubject>();
        var relations = new List<ContentImpactRelation>();
        var queue = new Queue<ContentSubject>();
        foreach (var root in roots)
        {
            if (distances.TryAdd(root, 0))
            {
                order.Add(new(root, 0));
                queue.Enqueue(root);
            }
        }

        while (queue.Count > 0)
        {
            var subject = queue.Dequeue();
            var distance = distances[subject];
            if (distance >= MaxDistance)
            {
                continue;
            }

            foreach (var relation in catalog.RelationsFrom(subject))
            {
                relations.Add(relation);
                if (distances.TryAdd(relation.To, distance + 1))
                {
                    order.Add(new(relation.To, distance + 1));
                    queue.Enqueue(relation.To);
                }
            }
        }

        return (order, relations);
    }

    /// <summary>
    /// Whether the fact touches the subject, directly or through catalog relations.
    /// </summary>
    /// <param name="factSubjects">The subjects the fact names.</param>
    /// <param name="target">The subject to look for.</param>
    /// <param name="catalog">The relation catalog.</param>
    /// <returns>True when the walk reaches the target.</returns>
    public static bool Touches(IEnumerable<ContentSubject> factSubjects, ContentSubject target, IContentImpactCatalog catalog) =>
        Walk(factSubjects, catalog).Subjects.Any(impacted => impacted.Subject == target);
}
