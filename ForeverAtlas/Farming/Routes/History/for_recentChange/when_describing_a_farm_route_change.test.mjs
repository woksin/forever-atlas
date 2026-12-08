// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['farm-route-version-changed', 'en', 'Farm route version changed'],
    ['farm-route-version-changed', undefined, 'Farm route version changed'],
    ['farm-route-version-changed', 'nb', 'Farmruteversjonen ble endret'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
