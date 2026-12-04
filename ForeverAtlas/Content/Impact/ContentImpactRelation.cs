namespace ForeverAtlas.Content.Impact;

/// <summary>
/// Why a change in one subject touches another.
/// </summary>
public enum ImpactRelationKind
{
    /// <summary>The item is an input of the recipe.</summary>
    InputOf,

    /// <summary>The recipe produces the item.</summary>
    Produces,

    /// <summary>The recipe belongs to the profession.</summary>
    PartOfProfession,

    /// <summary>The item is gathered or dropped by the activity.</summary>
    ObtainedFrom,

    /// <summary>The activity yields the item.</summary>
    Yields,

    /// <summary>The activity uses the item.</summary>
    Consumes,

    /// <summary>The content gates the activity.</summary>
    Unlocks
}

public record ContentImpactRelation(ContentSubject From, ContentSubject To, ImpactRelationKind Kind);
