// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { inTabOrder, linkedMarketTab, MarketTab, separatePages } from '../marketTabs.ts';

const panels = Object.fromEntries(Object.values(MarketTab).map(tab => [tab, {}]));

test('every in-page tab that is shown opens from the URL', () => {
    for (const { id } of inTabOrder(panels).filter(tab => !separatePages.includes(tab.id))) {
        const query = new URLSearchParams({ tab: id }).toString();
        assert.equal(linkedMarketTab(new URLSearchParams(query).get('tab')), id);
    }
});

test('no tab, an unknown tab and the separate pages open the screener', () => {
    for (const value of [null, '', 'nothing', 'Sell', ...separatePages]) assert.equal(linkedMarketTab(value), MarketTab.Screener);
});
