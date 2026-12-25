import assert from 'node:assert/strict';
import { test } from 'node:test';
import { addCouncilDrops, chooseCouncilItem, maxCouncilDrops, noCouncilDrops, skipCouncilDrop } from '../councilDrops.ts';

test('choosing an item twice keeps one drop, and choosing a skipped one reopens it', () => {
    const first = chooseCouncilItem(noCouncilDrops, 19019).queue;
    const again = chooseCouncilItem(skipCouncilDrop(first), 19019).queue;
    assert.deepEqual(again.drops.map(drop => [drop.itemId, drop.status]), [[19019, 'open']]);
    assert.equal(again.currentKey, again.drops[0].key);
});

test('choosing a new item on a full list changes nothing and reports it', () => {
    const queue = addCouncilDrops(noCouncilDrops, '7 '.repeat(maxCouncilDrops)).queue;
    const chosen = chooseCouncilItem(queue, 8);
    assert.equal(chosen.full, true);
    assert.deepEqual(chosen.queue, queue);
});
