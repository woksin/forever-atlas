// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['timer-redated', 'en', 'Timer “{label}” re-dated'],
    ['timer-dismissed', undefined, 'Timer “{label}” dismissed'],
    ['timer-redated', 'nb', 'Ny dato for tidtakeren «{label}»'],
    ['timer-dismissed', 'nb', 'Tidtakeren «{label}» ble fjernet'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
