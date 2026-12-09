// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['character-linked', 'en', '{owner} linked to {other}'],
    ['character-unlinked', 'en', 'Link from {owner} to {other} removed'],
    ['character-linked', undefined, '{owner} linked to {other}'],
    ['character-linked', 'nb', '{owner} ble koblet til {other}'],
    ['character-unlinked', 'nb', 'Koblingen fra {owner} til {other} ble fjernet'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
