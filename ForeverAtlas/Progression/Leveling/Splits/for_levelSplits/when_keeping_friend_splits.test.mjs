// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { maxFriends, readFriendSplits, writeFriendSplits } from '../friendSplitsStorage.ts';
import { maxSplitsFileBytes, parseSplitsText } from '../splitsFile.ts';

const friend = { version: 1, nickname: 'Runner', levels: [{ level: 3, seconds: 12, estimated: true }] };

const browserStorage = () => {
    const values = new Map();
    return { getItem: key => values.get(key), setItem: (key, value) => values.set(key, value), removeItem: key => values.delete(key) };
};

test('ignores a tampered stored document without losing a valid friend', () => {
    const tampered = { ...friend, levels: [{ ...friend.levels[0], characterId: 'Not allowed' }] };
    const storage = { getItem: () => JSON.stringify([tampered, friend]) };
    assert.deepEqual(readFriendSplits('workspace', storage), [friend]);
});

test('keeps saved friends separate and removes only the workspace cleared in this browser', () => {
    const storage = browserStorage();
    const otherFriend = { ...friend, nickname: 'Other runner' };
    writeFriendSplits('first-workspace', [friend], storage);
    writeFriendSplits('second-workspace', [otherFriend], storage);
    assert.deepEqual(readFriendSplits('first-workspace', storage), [friend]);
    writeFriendSplits('first-workspace', [], storage);
    assert.deepEqual(readFriendSplits('first-workspace', storage), []);
    assert.deepEqual(readFriendSplits('second-workspace', storage), [otherFriend]);
});

test('keeps a valid import even when normalizing its seconds makes the stored JSON larger than the file limit', () => {
    const storage = browserStorage();
    const levels = Array.from({ length: 350 }, (_, index) => `{"level":${index + 1},"seconds":3e7,"estimated":true}`);
    const result = parseSplitsText(`{"version":1,"nickname":"Runner","levels":[${levels.join(',')}]}`);
    assert.equal(result.kind, 'accepted');
    assert.ok(JSON.stringify(result.splits).length > maxSplitsFileBytes);
    writeFriendSplits('workspace', [result.splits], storage);
    assert.deepEqual(readFriendSplits('workspace', storage), [result.splits]);
});

test('does not replace a full list with more friends than the cap allows', () => {
    const storage = browserStorage();
    const full = Array.from({ length: maxFriends }, (_, index) => ({ ...friend, nickname: `Runner ${index + 1}` }));
    writeFriendSplits('workspace', full, storage);
    assert.equal(writeFriendSplits('workspace', [...full, friend], storage), false);
    assert.deepEqual(readFriendSplits('workspace', storage), full);
});

test('unavailable storage behaves as empty and reports a failed save', () => {
    const unavailable = () => { throw new Error('Storage blocked'); };
    const storage = { getItem: unavailable, setItem: unavailable, removeItem: unavailable };
    assert.deepEqual(readFriendSplits('workspace', storage), []);
    assert.equal(writeFriendSplits('workspace', [friend], storage), false);
});
