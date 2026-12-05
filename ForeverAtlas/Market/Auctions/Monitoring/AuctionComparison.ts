// Hand-written stand-in for the Arc proxy; regenerate from AuctionComparison.cs with the backend build.
export enum AuctionComparison {
    unknownMarket = 0,
    noAsk = 1,
    unverifiedAsk = 2,
    askNotRecent = 3,
    noBuyout = 4,
    listingNotRecent = 5,
    undercut = 6,
    notUndercut = 7,
}
