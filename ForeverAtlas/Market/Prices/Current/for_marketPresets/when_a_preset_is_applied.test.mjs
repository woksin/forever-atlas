// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { canSaveAsView, marketPresets } from '../marketPresets.ts';

const preset = id => marketPresets.find(candidate => candidate.id === id);

test('below usual price asks the server for listed asks at least 10% under the reference, deepest discount first', () =>
    assert.deepEqual(preset('belowUsual'), { id: 'belowUsual', sortBy: 'discountPercent', direction: 'desc', onlyListed: true, minDiscountPercent: 10 }));

test('only a sort-only preset can be copied into a saved view', () => {
    assert.equal(canSaveAsView(preset('movedThisWeek')), true);
    for (const id of ['belowUsual', 'sellsFast', 'ownCraftsThatSell']) {
        assert.equal(canSaveAsView(preset(id)), false, id);
    }
});
