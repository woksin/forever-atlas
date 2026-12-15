// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { applyPreset, canSaveAsView, marketPresets } from '../marketPresets.ts';

const preset = id => marketPresets.find(candidate => candidate.id === id);
const rows = [
    { id: 'a', askCopper: 95, referenceCopper: 100 },
    { id: 'b', askCopper: 70, referenceCopper: 100 },
    { id: 'c', askCopper: 80, referenceCopper: 100 },
    { id: 'd', askCopper: null, referenceCopper: 100 },
    { id: 'e', askCopper: 10, referenceCopper: null },
];

test('below usual price keeps asks at least 10% under the reference, deepest discount first', () =>
    assert.deepEqual(applyPreset(preset('belowUsual'), rows).map(row => row.id), ['b', 'c']));

test('a row without a priced reference or ask is never offered as below the usual price', () =>
    assert.deepEqual(applyPreset(preset('belowUsual'), rows.filter(row => row.id === 'd' || row.id === 'e')), []));

test('a sort-only preset leaves the rows alone and can be saved as a view; a filtering one cannot', () => {
    assert.equal(applyPreset(preset('movedThisWeek'), rows), rows);
    assert.equal(canSaveAsView(preset('movedThisWeek')), true);
    assert.equal(canSaveAsView(preset('belowUsual')), false);
});
