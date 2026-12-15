// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { buildWorklist, formatWorklistIds } from '../buildWorklist.ts';

const evidence = (itemId, characterId, location, count) => ({ itemId, characterId, location, count });

test('keeps an item until the live catalog has a name, regardless of its icon', () => {
    const rows = [{ ...evidence(10, 'A', 'bank', 8), itemName: 'Not a catalog observation' }];
    for (const name of ['', '   ', undefined]) {
        assert.deepEqual(buildWorklist(rows, [{ observation: { itemId: 10, name, icon: 123 } }]).map(row => row.itemId), [10]);
    }
    assert.deepEqual(buildWorklist(rows, [{ observation: { itemId: 10, name: 'Observed name' } }]), []);
});

test('combines counts by item, character and location and uses item ID to break ties', () => {
    const rows = [
        evidence(30, 'A', 'bags', 4), evidence(10, 'A', 'bank', 2), evidence(20, 'B', 'farmLoot', 4),
        evidence(10, 'A', 'bank', 1), evidence(10, 'B', 'bank', 2), evidence(10, 'B', 'lootAward', 1),
        evidence(0, 'B', 'bags', 9),
    ];
    assert.deepEqual(buildWorklist(rows, []), [
        { itemId: 10, count: 6, locations: [evidence(10, 'A', 'bank', 3), evidence(10, 'B', 'bank', 2), evidence(10, 'B', 'lootAward', 1)] },
        { itemId: 20, count: 4, locations: [evidence(20, 'B', 'farmLoot', 4)] },
        { itemId: 30, count: 4, locations: [evidence(30, 'A', 'bags', 4)] },
    ]);
});

test('formats one ID per line in worklist order', () => {
    assert.equal(formatWorklistIds([{ itemId: 30 }, { itemId: 20 }]), '30\n20');
});
