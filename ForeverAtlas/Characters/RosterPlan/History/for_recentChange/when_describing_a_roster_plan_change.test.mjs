// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['roster-plan-set', 'en', 'Roster plan saved for {owner}'],
    ['roster-plan-cleared', 'en', 'Roster plan cleared for {owner}'],
    ['roster-plan-set', undefined, 'Roster plan saved for {owner}'],
    ['roster-plan-set', 'nb', 'Rolle- og yrkesplanen til {owner} ble lagret'],
    ['roster-plan-cleared', 'nb', 'Rolle- og yrkesplanen til {owner} ble tømt'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
