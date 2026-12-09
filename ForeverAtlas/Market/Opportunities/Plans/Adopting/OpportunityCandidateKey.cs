namespace ForeverAtlas.Market.Opportunities.Plans.Adopting;

public record OpportunityCandidateKey(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator OpportunityCandidateKey(string value) => new(value);
}
