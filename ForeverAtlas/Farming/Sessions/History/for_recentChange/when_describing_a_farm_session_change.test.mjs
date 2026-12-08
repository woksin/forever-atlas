// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['farm-session-note-added', 'en', 'Farming session note added'],
    ['farm-session-note-removed', 'en', 'Farming session note removed'],
    ['farm-session-route-changed', 'en', 'Farm route link changed for {owner}'],
    ['farm-session-note-added', undefined, 'Farming session note added'],
    ['farm-session-note-added', 'nb', 'Øktnotatet ble lagt til'],
    ['farm-session-note-removed', 'nb', 'Øktnotatet ble fjernet'],
    ['farm-session-route-changed', 'nb', 'Farmrutelenken for {owner} ble endret'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
