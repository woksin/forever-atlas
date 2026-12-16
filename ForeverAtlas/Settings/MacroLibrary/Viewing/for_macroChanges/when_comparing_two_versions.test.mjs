// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { macroChanges } from '../macroChanges.ts';

const macro = (id, name, icon = 'inv_icon', body = '/say hi') => ({ id, name, icon, body });

test('uses macro IDs to report additions, edits and removals', () => {
    const fixed = macro(1, 'Same');
    const removed = macro(3, 'Remove');
    const changed = macro(2, 'Renamed', 'different_icon', '/say bye');
    const added = macro(4, 'Add');
    assert.deepEqual(macroChanges([fixed, changed, added], [fixed, macro(2, 'Original'), removed]), [
        { macro: fixed }, { macro: changed, change: 'changed' }, { macro: added, change: 'added' }, { macro: removed, change: 'removed' },
    ]);
});

test('distinguishes a known empty baseline from an unavailable baseline', () => {
    const entry = macro(1, 'Travel');
    assert.deepEqual(macroChanges([entry], []), [{ macro: entry, change: 'added' }]);
    assert.deepEqual(macroChanges([entry], undefined), [{ macro: entry }]);
});
