namespace ForeverAtlas.Market.Providers.AuctionHouseTk;

/// <summary>
/// Configuration of the AuctionHouse.tk.gg adapter, bound from <c>Market:Providers:AuctionHouseTk</c>.
/// The adapter stays off until the terms were reviewed and both <see cref="Enabled"/> and <see cref="TermsReviewedOn"/> are set.
/// </summary>
public class AuctionHouseTkOptions
{
    public const string Section = "Market:Providers:AuctionHouseTk";

    public bool Enabled { get; set; }

    /// <summary>Date on which a person read the provider's terms and confirmed this use is permitted. Required to enable.</summary>
    public DateOnly? TermsReviewedOn { get; set; }

    public string BaseUrl { get; set; } = "https://auctionhouse.tk.gg";

    /// <summary>Only markets with these provider keys are fetched. Empty means none: a market must be chosen explicitly.</summary>
    public string[] Markets { get; set; } = [];

    /// <summary>Column names of the provider's declared row schema, mapped to the fields this application reads.</summary>
    public AuctionHouseTkColumns Columns { get; set; } = new();

    public bool IsPermitted => Enabled && TermsReviewedOn is not null;
}
