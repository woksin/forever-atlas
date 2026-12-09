// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['consumable-group-saved', 'en', 'Consumable group saved: {label}'],
    ['consumable-group-removed', 'en', 'Consumable group removed: {label}'],
    ['consumable-group-saved', undefined, 'Consumable group saved: {label}'],
    ['consumable-group-saved', 'nb', 'Forbruksvaregruppe lagret: {label}'],
    ['consumable-group-removed', 'nb', 'Forbruksvaregruppe fjernet: {label}'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
