// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['pvp-bonus-week-note-set', 'en', 'PvP bonus-week note set'],
    ['pvp-bonus-week-note-cleared', 'en', 'PvP bonus-week note cleared'],
    ['pvp-bonus-week-note-set', undefined, 'PvP bonus-week note set'],
    ['pvp-bonus-week-note-set', 'nb', 'Notatet om PvP-bonusuken ble lagret'],
    ['pvp-bonus-week-note-cleared', 'nb', 'Notatet om PvP-bonusuken ble fjernet'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
