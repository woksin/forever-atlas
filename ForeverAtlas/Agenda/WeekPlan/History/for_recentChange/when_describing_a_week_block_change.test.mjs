// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['week-block-placed', 'en', 'Week block “{label}” placed'],
    ['week-block-moved', undefined, 'Week block “{label}” moved'],
    ['week-block-removed', 'en', 'Week block “{label}” removed'],
    ['week-block-restored', 'en', 'Week block “{label}” put back'],
    ['week-block-placed', 'nb', 'Ukeblokken «{label}» ble lagt inn'],
    ['week-block-restored', 'nb', 'Ukeblokken «{label}» ble satt tilbake'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
