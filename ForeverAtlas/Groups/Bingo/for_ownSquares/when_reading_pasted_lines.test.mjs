// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { parseOwnSquares, squareList } from '../ownSquares.ts';

const texts = result => result.squares.map(square => square.text);

test('lines are trimmed, cleaned of control characters and not repeated', () => {
    const result = parseOwnSquares('  First one \r\n\r\nfirst ONE\nSec\u0007ond\tone\nTaken', ['taken']);
    assert.deepEqual(texts(result), ['First one', 'Second one']);
});

test('the same lines give the same ids', () => {
    assert.deepEqual(parseOwnSquares('One\nTwo').squares.map(square => square.id), parseOwnSquares(' ONE \ntwo').squares.map(square => square.id));
});

test('a too long line is reported and not cut', () => {
    const result = parseOwnSquares(`${'a'.repeat(60)}\n${'b'.repeat(61)}`);
    assert.deepEqual(texts(result), ['a'.repeat(60)]);
    assert.equal(result.tooLong, 1);
});

test('lines after the sixtieth square are reported', () => {
    const result = parseOwnSquares(Array.from({ length: 63 }, (_, index) => `Line ${index}`).join('\n'));
    assert.equal(result.squares.length, 60);
    assert.equal(result.overLimit, 3);
});

test('own squares are added to the built-in ones or replace them', () => {
    const builtIn = [{ id: 'built-in', text: 'Built in' }];
    const own = parseOwnSquares('Own').squares;
    assert.deepEqual(squareList(builtIn, own, false), [...builtIn, ...own]);
    assert.deepEqual(squareList(builtIn, own, true), own);
});
