using ForeverAtlas.Content.Timeline.Listing;

namespace ForeverAtlas.Content.Impact.Graph;

public record ImpactNode(ContentSubjectKind Kind, SubjectKey Key, string? Name, int Distance);

public record ImpactEdge(ContentSubjectKind FromKind, SubjectKey From, ContentSubjectKind ToKind, SubjectKey To, ImpactRelationKind Relation);

/// <summary>
/// What a content fact touches. Computed on read from the fact and the relation catalog, so a catalog change needs no rebuild.
/// </summary>
/// <param name="FactId">The fact.</param>
/// <param name="Status">Review state of the fact.</param>
/// <param name="NeedsRecalculation">True when the fact is verified: plans and forecasts over the nodes should be recalculated. Unverified facts never set it.</param>
/// <param name="Nodes">Touched subjects, nearest first.</param>
/// <param name="Edges">The relations walked.</param>
/// <param name="UnknownSubjects">Subjects the fact names that the catalog has no relations or name for.</param>
/// <param name="CatalogLabel">Where the relations come from.</param>
/// <param name="CatalogIsFixture">True when the relations are synthetic fixture data.</param>
[ReadModel]
public record ContentImpact(
    FactId FactId,
    ContentFactStatus Status,
    bool NeedsRecalculation,
    IEnumerable<ImpactNode> Nodes,
    IEnumerable<ImpactEdge> Edges,
    int UnknownSubjects,
    string CatalogLabel,
    bool CatalogIsFixture)
{
    public static async Task<ContentImpact?> ImpactForFact(FactId factId, IReadModels readModels, IContentImpactCatalog catalog)
    {
        var fact = await readModels.GetInstanceById<ContentTimelineEntry>(factId.Value);
        if (fact is null)
        {
            return null;
        }

        var (subjects, relations) = ContentImpactGraph.Walk(fact.Subjects, catalog);
        var nodes = subjects
            .Select(impacted => new ImpactNode(impacted.Subject.Kind, impacted.Subject.Key, catalog.NameOf(impacted.Subject), impacted.Distance))
            .ToArray();
        var edges = relations
            .Distinct()
            .Select(relation => new ImpactEdge(relation.From.Kind, relation.From.Key, relation.To.Kind, relation.To.Key, relation.Kind))
            .ToArray();
        return new(
            fact.Id,
            fact.Status,
            fact.Status.DrivesPlans(),
            nodes,
            edges,
            nodes.Count(node => node.Distance == 0 && node.Name is null),
            catalog.SourceLabel,
            catalog.IsFixture);
    }
}
