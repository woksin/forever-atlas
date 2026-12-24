// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { holdingLocations, inventorySections, inventoryTab, sectionOf, tabSearch, viewOf } from '../inventorySections.ts';

const sections = {
    all: 'items', bags: 'items', bank: 'items', equipped: 'items', mail: 'items', auction: 'items',
    explore: 'items', totals: 'items', currencies: 'items',
    routing: 'move', checklist: 'move', sellDown: 'move',
    restock: 'restock', vendorRun: 'restock',
    sources: 'sources', unnamed: 'sources', guildBank: 'sources',
};

test('every key opens in exactly one section', () => {
    for (const [key, section] of Object.entries(sections)) {
        assert.equal(inventoryTab(key), key);
        assert.equal(sectionOf(key).key, section, key);
        assert.equal(inventorySections.filter(entry => entry.views.includes(viewOf(key))).length, 1, key);
    }
});

test('the location keys open the holdings table with that location', () => {
    assert.deepEqual([...holdingLocations], ['all', 'bags', 'bank', 'equipped', 'mail', 'auction']);
    for (const location of holdingLocations) {
        assert.equal(inventoryTab(location), location);
        assert.equal(viewOf(location), 'all');
    }
});

test('no tab and an unknown tab open all holdings', () => {
    for (const value of [null, '', 'nothing', 'Bags']) assert.equal(inventoryTab(value), 'all');
});

test('switching tabs keeps the other query parameters', () => {
    const current = new URLSearchParams('workspace=w&character=c&tab=bags');
    assert.equal(tabSearch(current, 'routing').toString(), 'workspace=w&character=c&tab=routing');
    assert.equal(tabSearch(current, 'all').toString(), 'workspace=w&character=c');
});
