// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [locale, expected] of [
    ['en', 'Deal watch rule changed'],
    [undefined, 'Deal watch rule changed'],
    ['nb', 'Kjøpsregelen ble endret'],
]) {
    test(`a buy rule change is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions['auction-buy-rule-changed'](locale), expected);
    });
}
