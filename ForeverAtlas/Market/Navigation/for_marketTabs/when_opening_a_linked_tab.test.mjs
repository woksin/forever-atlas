// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { linkedMarketTab, MarketTab, separatePages } from '../marketTabs.ts';

test('every in-page tab opens from the URL', () => {
    for (const id of Object.values(MarketTab).filter(tab => !separatePages.includes(tab))) {
        const query = new URLSearchParams({ tab: id }).toString();
        assert.equal(linkedMarketTab(new URLSearchParams(query).get('tab')), id);
    }
});

test('no tab, an unknown tab and the separate pages open the screener', () => {
    for (const value of [null, '', 'nothing', 'Sell', ...separatePages]) assert.equal(linkedMarketTab(value), MarketTab.Screener);
});
