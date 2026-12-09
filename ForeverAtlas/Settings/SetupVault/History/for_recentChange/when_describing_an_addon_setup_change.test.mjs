// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['addon-setup-saved', 'en', 'Addon setup “{label}” saved'],
    ['addon-setup-removed', 'en', 'Addon setup “{label}” removed'],
    ['addon-setup-saved', undefined, 'Addon setup “{label}” saved'],
    ['addon-setup-saved', 'nb', 'Tilleggsoppsettet «{label}» ble lagret'],
    ['addon-setup-removed', 'nb', 'Tilleggsoppsettet «{label}» ble fjernet'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
