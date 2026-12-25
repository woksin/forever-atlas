import assert from 'node:assert/strict';
import { test } from 'node:test';
import { orderWanted } from '../councilWanted.ts';

test('names decide the order only between items with the same member count', () => {
    const item = (itemId, count) => ({ itemId, members: Array(count).fill({}) });
    const names = { 1: 'Cloak', 2: 'Axe', 3: 'Zweihander' };
    assert.deepEqual(orderWanted([item(1, 1), item(2, 1), item(3, 2)], id => names[id], 'en').map(row => row.itemId), [3, 2, 1]);
});
