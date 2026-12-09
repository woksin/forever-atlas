// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['restock-profile-saved', 'en', 'Restock profile of {owner} saved'],
    ['restock-profile-put-back', 'en', 'Restock profile of {owner} put back as it was'],
    ['restock-profile-saved', undefined, 'Restock profile of {owner} saved'],
    ['restock-profile-saved', 'nb', 'Påfyllingsprofilen til {owner} ble lagret'],
    ['restock-profile-put-back', 'nb', 'Påfyllingsprofilen til {owner} ble satt tilbake slik den var'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
