// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [locale, expected] of [
    ['en', 'Reserve for {item} changed'],
    [undefined, 'Reserve for {item} changed'],
    ['nb', 'Reserven for {item} ble endret'],
]) {
    test(`a reserve change is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions['item-reserve-set'](locale), expected);
    });
}
