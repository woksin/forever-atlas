// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { gearChanges } from '../gearChanges.ts';

const item = (slot, itemId, itemLevel) => ({ slot, itemId, itemLevel });

test('distinguishes swaps, equips and removals without treating item-level metadata as a swap', () => {
    const previous = [item(1, 100), item(5, 200), item(16, 400)];
    const current = [item(17, 500), item(1, 101), item(16, 400, 42)];

    assert.deepEqual(gearChanges(previous, current), [
        { kind: 'swap', slot: 1, before: 100, after: 101 },
        { kind: 'remove', slot: 5, item: 200 },
        { kind: 'equip', slot: 17, item: 500 },
    ]);
});
