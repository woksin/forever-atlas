// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** The tabs of the Market page and their `tab` query values, in the order they are shown. */
export const MarketTab = {
    Screener: 'screener',
    MyAuctions: 'my-auctions',
    ListingReview: 'listing-review',
    Sell: 'sell',
    Deals: 'deals',
    ScanCoach: 'scan-coach',
    Alerts: 'alerts',
    Wanted: 'wanted',
    Appraise: 'appraise',
    TradeChat: 'trade-chat',
    Portfolio: 'portfolio',
    Sources: 'sources',
    Index: 'index',
    Opportunities: 'opportunities',
} as const;

export type MarketTab = typeof MarketTab[keyof typeof MarketTab];

const tabs = Object.values(MarketTab);

/** One panel for every tab, so a tab cannot be listed without content, and no content shown without a link. */
export const inTabOrder = <TPanel extends object>(panels: Record<MarketTab, TPanel>) => tabs.map(id => ({ id, ...panels[id] }));

/** The tab a link opens. The index is a page of its own, so it is not opened as a tab. */
export const linkedMarketTab = (value: string | null): MarketTab =>
    tabs.find(tab => tab === value && tab !== MarketTab.Index) ?? MarketTab.Screener;
