// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['watchlist-group-changed', 'en', 'Watchlist group changed: {label}'],
    ['watchlist-item-organized', 'en', 'Watchlist groups or tags changed for {item}'],
    ['watchlist-group-changed', undefined, 'Watchlist group changed: {label}'],
    ['watchlist-group-changed', 'nb', 'Overvåkingsgruppe endret: {label}'],
    ['watchlist-item-organized', 'nb', 'Overvåkingsgrupper eller etiketter endret for {item}'],
    ['wanted-item-added', 'en', 'Wanted item {item} added for {owner}'],
    ['wanted-item-changed', 'en', 'Wanted item {item} for {owner} changed'],
    ['wanted-item-removed', 'nb', 'Ønsket {item} for {owner} ble fjernet'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
