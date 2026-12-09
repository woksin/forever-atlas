// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['character-archived', 'en', '{owner} archived'],
    ['character-restored', 'en', '{owner} restored from the archive'],
    ['character-archived', undefined, '{owner} archived'],
    ['character-archived', 'nb', '{owner} ble arkivert'],
    ['character-restored', 'nb', '{owner} ble hentet tilbake fra arkivet'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
