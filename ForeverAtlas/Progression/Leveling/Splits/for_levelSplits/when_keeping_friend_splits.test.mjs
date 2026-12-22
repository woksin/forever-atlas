// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { clearFriendSplits, friendSplitsKey, readFriendSplits, updateFriendSplits } from '../friendSplitsStorage.ts';
import { maxSplitsFileBytes, parseSplitsText } from '../splitsFile.ts';

const friend = { version: 1, nickname: 'Runner', levels: [{ level: 3, seconds: 12, estimated: true }] };

const browserStorage = () => {
    const values = new Map();
    return { getItem: key => values.get(key) ?? null, setItem: (key, value) => values.set(key, value), removeItem: key => values.delete(key) };
};

const documents = result => result.friends.map(({ splits }) => splits);

test('ignores a tampered stored document without overwriting it or losing a valid friend', () => {
    const tampered = { ...friend, levels: [{ ...friend.levels[0], characterId: 'Not allowed' }] };
    const storage = browserStorage();
    const key = friendSplitsKey('workspace');
    const raw = JSON.stringify([tampered, friend]);
    storage.setItem(key, raw);
    const reading = readFriendSplits('workspace', storage);
    assert.equal(reading.kind, 'storageUnreadable');
    assert.deepEqual(documents(reading), [friend]);
    assert.equal(updateFriendSplits('workspace', { add: friend }, storage).kind, 'storageUnreadable');
    assert.equal(storage.getItem(key), raw);
    assert.equal(clearFriendSplits('workspace', storage), true);
    assert.deepEqual(readFriendSplits('workspace', storage), { kind: 'ready', friends: [] });
});

test('keeps saved friends separate and removes only the workspace cleared in this browser', () => {
    const storage = browserStorage();
    const otherFriend = { ...friend, nickname: 'Other runner' };
    updateFriendSplits('first-workspace', { add: friend }, storage);
    updateFriendSplits('second-workspace', { add: otherFriend }, storage);
    assert.deepEqual(documents(readFriendSplits('first-workspace', storage)), [friend]);
    clearFriendSplits('first-workspace', storage);
    assert.deepEqual(documents(readFriendSplits('first-workspace', storage)), []);
    assert.deepEqual(documents(readFriendSplits('second-workspace', storage)), [otherFriend]);
});

test('keeps a valid import even when normalizing its seconds makes the stored JSON larger than the file limit', () => {
    const storage = browserStorage();
    const levels = Array.from({ length: 350 }, (_, index) => `{"level":${index + 1},"seconds":3e7,"estimated":true}`);
    const result = parseSplitsText(`{"version":1,"nickname":"Runner","levels":[${levels.join(',')}]}`);
    assert.equal(result.kind, 'accepted');
    assert.ok(JSON.stringify(result.splits).length > maxSplitsFileBytes);
    updateFriendSplits('workspace', { add: result.splits }, storage);
    assert.deepEqual(documents(readFriendSplits('workspace', storage)), [result.splits]);
});

test('uses the latest list for the cap and removes the selected import even if it has moved', () => {
    const storage = browserStorage();
    const add = splits => updateFriendSplits('workspace', { add: splits }, storage);
    const remove = id => updateFriendSplits('workspace', { remove: id }, storage);
    // One tab has two identical legacy imports on screen while another tab edits the list.
    storage.setItem(friendSplitsKey('workspace'), JSON.stringify([friend, friend]));
    const [first, second] = readFriendSplits('workspace', storage).friends;
    add({ ...friend, nickname: 'Another friend' });
    assert.equal(add(friend).kind, 'friendLimit');
    remove(first.id);
    const latest = remove(second.id);
    assert.equal(latest.kind, 'removed');
    assert.deepEqual(documents(latest).map(({ nickname }) => nickname), ['Another friend']);
    assert.equal(remove(second.id).kind, 'alreadyRemoved');
});

const inaccessible = () => { throw new Error('Storage blocked'); };
const badStorage = [
    ['a Storage API error', inaccessible],
    ['an empty string instead of a missing key', () => ''],
    ['malformed JSON', () => '{'],
];

for (const [problem, getItem] of badStorage) {
    test(`distinguishes ${problem} from an empty list and refuses to write`, () => {
        const storage = { getItem, setItem: () => assert.fail('Must not overwrite unreadable storage') };
        assert.deepEqual(readFriendSplits('workspace', storage), { kind: 'storageUnreadable', friends: [] });
        assert.equal(updateFriendSplits('workspace', { add: friend }, storage).kind, 'storageUnreadable');
    });
}

test('reports failed writes and explicit clears when storage blocks changes', () => {
    const storage = { getItem: () => null, setItem: inaccessible, removeItem: inaccessible };
    assert.equal(updateFriendSplits('workspace', { add: friend }, storage).kind, 'storageFailed');
    assert.equal(clearFriendSplits('workspace', storage), false);
});
