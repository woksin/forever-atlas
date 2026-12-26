// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { groupOf, MarketGroup, marketGroups, marketLocation, MarketTab, tabsIn, tabToOpen } from '../marketTabs.ts';

/** The values that links, saved views and bookmarks already use. */
const expected = {
    prices: ['screener', 'index', 'appraise'],
    selling: ['sell', 'my-auctions', 'listing-review', 'trade-chat'],
    buying: ['deals', 'wanted', 'alerts', 'opportunities'],
    trades: ['portfolio'],
    more: ['sources', 'scan-coach', 'higher-or-lower'],
};

test('every tab value is shown in exactly one group', () => {
    assert.deepEqual(Object.fromEntries(marketGroups.map(group => [group, tabsIn(group)])), expected);
    assert.deepEqual(marketGroups.flatMap(tabsIn).sort(), Object.values(MarketTab).sort());
    for (const tab of Object.values(MarketTab)) assert.ok(tabsIn(groupOf(tab)).includes(tab));
});

test('a group opens its first tab until another has been open in it', () => {
    assert.equal(tabToOpen(MarketGroup.Sell, {}), MarketTab.Sell);
    assert.equal(tabToOpen(MarketGroup.Sell, { [MarketGroup.Sell]: MarketTab.TradeChat }), MarketTab.TradeChat);
});

test('choosing a tab keeps the workspace and market and drops what belonged to the view left', () => {
    const search = '?workspace=w&market=m&tab=screener&tableView=t&v=2';
    assert.deepEqual(marketLocation(MarketTab.Deals, search), { pathname: '/market', search: '?workspace=w&market=m&tab=deals' });
    assert.deepEqual(marketLocation(MarketTab.Index, search), { pathname: '/market/index', search: '?workspace=w&market=m' });
    assert.deepEqual(marketLocation(MarketTab.HigherOrLower, ''), { pathname: '/market/higher-or-lower', search: '' });
});
