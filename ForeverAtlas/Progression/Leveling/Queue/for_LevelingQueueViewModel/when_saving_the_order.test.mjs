import assert from 'node:assert/strict';
import test from 'node:test';
import { LevelingQueueViewModel } from '../LevelingQueueViewModel.ts';

const id = value => ({ toString: () => value });
const a = id('a');
const b = id('b');

test('a refused save keeps the draft and shows the server messages', async () => {
    const queue = new LevelingQueueViewModel();
    queue.move([a, b], 0, 1);
    const saved = await queue.save({ execute: async () => ({ isSuccess: false, validationResults: [{ message: 'Inactive.' }] }) }, () => {}, 'Fallback');

    assert.equal(saved, false);
    assert.deepEqual(queue.errors, ['Inactive.']);
    assert.deepEqual(queue.draft?.map(String), ['b', 'a']);
    assert.equal(queue.busy, false);
});

test('a thrown save reports the fallback; an accepted save drops the draft', async () => {
    const queue = new LevelingQueueViewModel();
    queue.add([a], b);
    await queue.save({ execute: async () => { throw new Error('offline'); } }, () => {}, 'Fallback');
    assert.deepEqual(queue.errors, ['Fallback']);

    assert.equal(await queue.save({ execute: async () => ({ isSuccess: true }) }, () => {}, 'Fallback'), true);
    assert.equal(queue.draft, undefined);
    assert.equal(queue.succeeded, true);
    assert.deepEqual(queue.errors, []);
});

test('the draft ignores characters that left the roster', () => {
    const queue = new LevelingQueueViewModel();
    queue.remove([a, b], a);
    assert.deepEqual(queue.orderFor([a, b], new Set(['b'])).map(String), ['b']);
    queue.discard();
    assert.deepEqual(queue.orderFor([a, b], new Set(['b'])).map(String), ['a', 'b']);
});
