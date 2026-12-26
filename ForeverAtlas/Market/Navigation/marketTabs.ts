// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** The pages and tabs of Market and their `tab` query values. The order here is the order shown within a group. */
export const MarketTab = {
    Screener: 'screener',
    Index: 'index',
    Appraise: 'appraise',
    Sell: 'sell',
    MyAuctions: 'my-auctions',
    ListingReview: 'listing-review',
    TradeChat: 'trade-chat',
    Deals: 'deals',
    Wanted: 'wanted',
    Alerts: 'alerts',
    Opportunities: 'opportunities',
    Portfolio: 'portfolio',
    Sources: 'sources',
    ScanCoach: 'scan-coach',
    HigherOrLower: 'higher-or-lower',
} as const;

export type MarketTab = typeof MarketTab[keyof typeof MarketTab];

/** The first row of Market, in the order shown. */
export const MarketGroup = {
    Prices: 'prices',
    Sell: 'selling',
    Buy: 'buying',
    Trades: 'trades',
    More: 'more',
} as const;

export type MarketGroup = typeof MarketGroup[keyof typeof MarketGroup];

/** A record, so that a new tab does not compile until it has a group. */
const groupByTab: Record<MarketTab, MarketGroup> = {
    [MarketTab.Screener]: MarketGroup.Prices,
    [MarketTab.Index]: MarketGroup.Prices,
    [MarketTab.Appraise]: MarketGroup.Prices,
    [MarketTab.Sell]: MarketGroup.Sell,
    [MarketTab.MyAuctions]: MarketGroup.Sell,
    [MarketTab.ListingReview]: MarketGroup.Sell,
    [MarketTab.TradeChat]: MarketGroup.Sell,
    [MarketTab.Deals]: MarketGroup.Buy,
    [MarketTab.Wanted]: MarketGroup.Buy,
    [MarketTab.Alerts]: MarketGroup.Buy,
    [MarketTab.Opportunities]: MarketGroup.Buy,
    [MarketTab.Portfolio]: MarketGroup.Trades,
    [MarketTab.Sources]: MarketGroup.More,
    [MarketTab.ScanCoach]: MarketGroup.More,
    [MarketTab.HigherOrLower]: MarketGroup.More,
};

const tabs = Object.values(MarketTab);

/** Tabs that lead to a page of their own. */
export const separatePages: readonly MarketTab[] = [MarketTab.Index, MarketTab.HigherOrLower];

export const marketGroups: readonly MarketGroup[] = Object.values(MarketGroup);

export const groupOf = (tab: MarketTab): MarketGroup => groupByTab[tab];

export const tabsIn = (group: MarketGroup): MarketTab[] => tabs.filter(tab => groupByTab[tab] === group);

/** The tab choosing a group opens: the one last open in it, otherwise its first. */
export const tabToOpen = (group: MarketGroup, lastOpen: Partial<Record<MarketGroup, MarketTab>>): MarketTab =>
    lastOpen[group] ?? tabsIn(group)[0];

/** The tab a link opens. A separate page is not opened as a tab. */
export const linkedMarketTab = (value: string | null): MarketTab =>
    tabs.find(tab => tab === value && !separatePages.includes(tab)) ?? MarketTab.Screener;

/**
 * Where choosing a tab leads. The workspace and market stay in the address;
 * a candidate version and a saved table view belong to the view being left.
 */
export const marketLocation = (tab: MarketTab, search: string) => {
    const query = new URLSearchParams(search);
    query.delete('tab');
    query.delete('v');
    // The saved view parameter of `tableForSavedView`, which this module cannot import into a Node spec.
    if (tab !== MarketTab.Screener) query.delete('tableView');
    const separate = separatePages.includes(tab);
    if (!separate) query.set('tab', tab);
    const next = query.toString();
    return { pathname: separate ? `/market/${tab}` : '/market', search: next ? `?${next}` : '' };
};
