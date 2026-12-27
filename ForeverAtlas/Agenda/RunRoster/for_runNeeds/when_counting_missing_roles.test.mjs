// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { missingRoles } from '../runNeeds.ts';

test('only roles with too few confirmed are listed', () => {
    assert.equal(missingRoles([
        { label: 'Tank', confirmed: 2, wanted: 2 },
        { label: 'Healer', confirmed: 3, wanted: 4 },
        { label: 'Damage', confirmed: 9, wanted: 13 },
    ]), '1 × healer, 4 × damage');
});

test('more confirmed than wanted, or no wanted number, is not a need', () => {
    assert.equal(missingRoles([{ label: 'Tank', confirmed: 3, wanted: 2 }, { label: 'Healer', confirmed: 0, wanted: null }]), '');
});
