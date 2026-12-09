// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['tracked-weapon-type-changed', 'en', 'Tracked weapon type for {owner} changed'],
    ['tracked-weapon-type-changed', undefined, 'Tracked weapon type for {owner} changed'],
    ['tracked-weapon-type-changed', 'nb', 'Våpentypen som følges for {owner}, ble endret'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
