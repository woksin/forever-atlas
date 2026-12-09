// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['gdkp-cash-recorded', 'en', 'GDKP entry for “{label}” recorded'],
    ['gdkp-cash-recorded', undefined, 'GDKP entry for “{label}” recorded'],
    ['gdkp-cash-revised', 'en', 'GDKP entry for “{label}” revised'],
    ['gdkp-cash-voided', 'en', 'GDKP entry for “{label}” voided'],
    ['gdkp-cash-unvoided', 'en', 'GDKP entry for “{label}” restored'],
    ['gdkp-cash-recorded', 'nb', 'GDKP-oppføringen for «{label}» ble registrert'],
    ['gdkp-cash-revised', 'nb', 'GDKP-oppføringen for «{label}» ble endret'],
    ['gdkp-cash-voided', 'nb', 'GDKP-oppføringen for «{label}» ble annullert'],
    ['gdkp-cash-unvoided', 'nb', 'GDKP-oppføringen for «{label}» ble gjenopprettet'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
