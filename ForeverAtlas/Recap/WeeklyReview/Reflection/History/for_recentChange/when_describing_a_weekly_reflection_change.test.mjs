// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [locale, expected] of [
    ['en', 'Weekly reflection changed'],
    [undefined, 'Weekly reflection changed'],
    ['nb', 'Ukerefleksjonen ble endret'],
]) {
    test(`a weekly reflection change is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions['weekly-reflection-changed'](locale), expected);
    });
}
