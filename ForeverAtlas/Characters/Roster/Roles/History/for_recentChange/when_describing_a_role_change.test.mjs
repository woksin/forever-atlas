// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['character-roles-set', 'en', 'Roles of {owner} changed'],
    ['character-roles-set', undefined, 'Roles of {owner} changed'],
    ['character-roles-set', 'nb', 'Rollene til {owner} ble endret'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
