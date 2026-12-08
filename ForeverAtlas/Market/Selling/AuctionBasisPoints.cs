namespace ForeverAtlas.Market.Selling;

public record AuctionBasisPoints(int Value) : ConceptAs<int>(Value)
{
    public static implicit operator AuctionBasisPoints(int value) => new(value);
}
