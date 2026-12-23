import assert from 'node:assert/strict';
import { test } from 'node:test';
import { addCouncilDrops, clearCouncilDrops, decideCouncilDrop, maxCouncilDrops, nextCouncilDrop, noCouncilDrops,
    openCouncilDrop, skipCouncilDrop } from '../councilDrops.ts';

const link = (id, name) => `|cffff8000|Hitem:${id}::::::::60:::::|h[${name}]|h|r`;
const queueOf = input => addCouncilDrops(noCouncilDrops, input).queue;
const ids = queue => queue.drops.map(drop => drop.itemId);
const statuses = queue => queue.drops.map(drop => drop.status);

test('every pasted form is read in order, and text that is not an item is returned', () => {
    const links = link(19019, 'Thunderfury, Blessed Blade of the Windseeker') + link(18814, 'Choker of the Fire Lord');
    const { queue, unread } = addCouncilDrops(noCouncilDrops,
        `${links}\nitem:17182::::, https://www.wowhead.com/classic/item=18803/finkles\r\n16901 16901\nBlade of 1000 Truths, 0`);
    assert.deepEqual(ids(queue), [19019, 18814, 17182, 18803, 16901, 16901]);
    assert.deepEqual(unread, ['Blade of 1000 Truths', '0']);
});

test('a decision marks one copy of an item, and never a drop added after clearing', () => {
    const queue = queueOf('19019, 19019');
    const [first, second] = queue.drops;
    assert.deepEqual(statuses(decideCouncilDrop(queue, second.key)), ['open', 'decided']);
    const refilled = addCouncilDrops(clearCouncilDrops(queue), '19019').queue;
    assert.deepEqual(statuses(decideCouncilDrop(refilled, first.key)), ['open']);
});

test('next passes decided and skipped drops, wraps round, and a skipped drop reopens when chosen', () => {
    const start = queueOf('1 2 3 4');
    const [first, second, third, fourth] = start.drops.map(drop => drop.key);
    const skipped = skipCouncilDrop(openCouncilDrop(decideCouncilDrop(start, second), third));
    assert.equal(nextCouncilDrop(openCouncilDrop(skipped, first)).key, fourth);
    assert.equal(nextCouncilDrop(openCouncilDrop(skipped, fourth)).key, first);
    assert.equal(nextCouncilDrop(decideCouncilDrop(openCouncilDrop(skipped, fourth), first)), undefined);
    assert.deepEqual(statuses(openCouncilDrop(skipped, third)), ['open', 'decided', 'open', 'open']);
});

test('several items added later do not replace the open drop, but a single item opens', () => {
    const queue = queueOf('1 2');
    assert.equal(addCouncilDrops(queue, '3 4').queue.currentKey, queue.drops[0].key);
    const single = addCouncilDrops(queue, '1').queue;
    assert.equal(single.currentKey, single.drops[2].key);
});

test('items beyond the limit are returned', () => {
    const { queue, overLimit } = addCouncilDrops(noCouncilDrops, `${'7 '.repeat(maxCouncilDrops)}8 9`);
    assert.equal(queue.drops.length, 40);
    assert.deepEqual(overLimit, ['8', '9']);
});
