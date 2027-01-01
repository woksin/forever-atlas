// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { inventoryTab } from '../../../Inventory/Navigation/inventorySections.ts';
import { linkedMarketTab } from '../../../Market/Navigation/marketTabs.ts';
import { progressionTab } from '../../../Progression/Navigation/progressionSections.ts';
import { matchNames } from '../matchNames.ts';
import { searchableViews, viewKey } from '../searchableViews.ts';
import { searchWords } from '../searchWords.ts';

const named = [
    { key: '/inventory:restock', label: 'Restock' },
    { key: '/groups/splits', label: 'Group splits' },
    { key: '/market:appraise', label: 'Appraise a list' },
    { key: '/agenda/one-more-run', label: 'One more run?' },
    { key: '/workshop/craft-for-a-player', label: 'Craft for a player' },
    { key: '/somewhere', label: 'Worth a look' },
];
const find = term => matchNames(term, named, entry => entry.key).map(entry => entry.key);

test('a view is found by part of its name', () => assert.deepEqual(find('stoc'), ['/inventory:restock']));

test('another word finds a page from three characters', () => {
    assert.deepEqual(find('gdk'), ['/groups/splits']);
    assert.deepEqual(find('gd'), []);
});

test('a name comes before another word', () => assert.deepEqual(find('worth'), ['/somewhere', '/market:appraise']));

for (const term of ['time left', 'tid igjen']) {
    test(`${term} finds the run calculator`, () => assert.deepEqual(find(term), ['/agenda/one-more-run']));
}

for (const term of ['crafting fee', 'pris for å lage']) {
    test(`${term} finds the crafting price calculator`, () => assert.deepEqual(find(term), ['/workshop/craft-for-a-player']));
}

const opened = {
    '/inventory': inventoryTab,
    '/market': linkedMarketTab,
    '/progression': value => progressionTab(value).key,
};

test('every address opens the view it names', () => {
    for (const view of searchableViews.filter(entry => entry.params && opened[entry.page])) {
        assert.equal(opened[view.page](view.params.tab), view.id);
    }
});

test('no two views share an address', () => {
    const addresses = searchableViews.map(view => `${view.path}?${new URLSearchParams(view.params)}`);
    assert.equal(new Set(addresses).size, addresses.length);
});

test('search words are lower case and name a known view', () => {
    const keys = searchableViews.map(viewKey);
    for (const [key, words] of Object.entries(searchWords)) {
        if (key.includes(':')) assert.ok(keys.includes(key), key);
        for (const word of words) assert.equal(word, word.toLowerCase());
    }
});
