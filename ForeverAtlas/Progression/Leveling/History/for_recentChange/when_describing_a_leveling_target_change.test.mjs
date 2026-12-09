// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['leveling-target-set', 'en', 'Leveling target set for {owner}'],
    ['leveling-target-cleared', 'en', 'Leveling target cleared for {owner}'],
    ['leveling-target-set', undefined, 'Leveling target set for {owner}'],
    ['leveling-target-set', 'nb', 'Nivåmålet for {owner} ble satt'],
    ['leveling-target-cleared', 'nb', 'Nivåmålet for {owner} ble fjernet'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
