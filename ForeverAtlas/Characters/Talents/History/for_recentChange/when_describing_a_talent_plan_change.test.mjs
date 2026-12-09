// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['talent-plan-changed', 'en', 'Talent plans for {owner} changed: {label}'],
    ['talent-plan-changed', undefined, 'Talent plans for {owner} changed: {label}'],
    ['talent-plan-changed', 'nb', 'Talentplanene til {owner} ble endret: {label}'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
