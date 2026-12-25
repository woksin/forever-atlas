// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { changeBingo, emptyBingo, readBingo, writeBingo } from '../bingoStorage.ts';
import { parseOwnSquares, squareList } from '../ownSquares.ts';

const unavailable = () => { throw new Error('storage is unavailable'); };
const state = { word: 'Onyxia', name: 'Kari', own: 'A line', onlyOwn: false, ticked: ['flask'] };

for (const stored of [null, 'not json', '4', '{}', JSON.stringify({ ...state, ticked: [1] }), JSON.stringify({ ...state, word: 1 })]) {
    test(`a stored value of ${stored} gives an empty start`, () => {
        assert.deepEqual(readBingo('workspace', { getItem: () => stored }), emptyBingo);
    });
}

test('a stored game is read back', () => {
    const values = new Map();
    writeBingo('workspace', state, { setItem: (key, value) => values.set(key, value) });
    assert.deepEqual(readBingo('workspace', { getItem: key => values.get(key) ?? null }), state);
});

test('unavailable storage neither breaks reading nor writing', () => {
    assert.deepEqual(readBingo('workspace', { getItem: unavailable }), emptyBingo);
    assert.doesNotThrow(() => writeBingo('workspace', state, { setItem: unavailable }));
});

const listOf = value => squareList([], parseOwnSquares(value.own).squares, value.onlyOwn);

for (const [label, change, ticked] of [
    ['the word changes', { word: 'Core' }, []],
    ['the name changes', { name: 'Ola' }, []],
    ['the list changes', { own: 'Another line' }, []],
    ['only capitals and spaces change', { word: ' ONYXIA ' }, ['flask']],
    ['the same list is saved again', { own: 'A line\n\n' }, ['flask']],
]) {
    test(`ticks when ${label}`, () => assert.deepEqual(changeBingo(state, change, listOf).ticked, ticked));
}
