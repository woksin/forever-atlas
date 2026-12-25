// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { buildGame, differsEnough, roundsPerGame, usableItems } from '../priceGame.ts';

const now = new Date('2026-05-10T12:00:00Z');
const price = overrides => ({
    itemId: 1, itemName: 'Runecloth', askCopper: 100, observedAt: '2026-05-10T10:00:00Z',
    providerId: 'auctionator-scan', factType: 'observed', isFixture: false, ...overrides,
});
const items = (count, copper = index => 100 * 2 ** (index % 8) + index) =>
    Array.from({ length: count }, (_, index) => ({ itemId: index + 1, name: `Item ${index + 1}`, copper: copper(index) }));

for (const [higher, lower, expected] of [[1000, 900, false], [1000, 899, true], [1000, 901, false], [100, 100, false]]) {
    test(`${higher} and ${lower} are ${expected ? '' : 'not '}far enough apart`, () => {
        assert.equal(differsEnough(higher, lower), expected);
        assert.equal(differsEnough(lower, higher), expected);
    });
}

for (const [label, overrides, expected] of [
    ['an own recent scan price', {}, 1],
    ['another source', { providerId: 'auctionhousetk' }, 0],
    ['fixture data', { isFixture: true }, 0],
    ['a price exactly seven days old', { observedAt: '2026-05-03T12:00:00Z' }, 1],
    ['a price older than seven days', { observedAt: '2026-05-03T11:59:59Z' }, 0],
    ['a time that is only the file time', { factType: 'inferred' }, 0],
    ['an unreadable time', { observedAt: 'never' }, 0],
    ['a future time', { observedAt: '2026-05-11T10:00:00Z' }, 0],
    ['no price', { askCopper: undefined }, 0],
    ['a zero price', { askCopper: 0 }, 0],
    ['no known name', { itemName: '' }, 0],
]) {
    test(`usable items with ${label}`, () => {
        assert.equal(usableItems([price(overrides)], row => row.itemName || undefined, now).length, expected);
    });
}

test('a game has ten valid rounds that repeat neither a pair nor, with enough items, an item', () => {
    const rounds = buildGame(items(40), 7);
    assert.equal(rounds.length, roundsPerGame);
    assert.ok(rounds.every(([first, second]) => differsEnough(first.copper, second.copper)));
    assert.equal(new Set(rounds.flat().map(item => item.itemId)).size, 2 * roundsPerGame);
});

test('items are reused, without repeating a pair, when only one price stands apart', () => {
    const rounds = buildGame(items(20, index => index ? 100 : 500), 1);
    assert.equal(new Set(rounds.map(round => round.map(item => item.itemId).sort().join(':'))).size, roundsPerGame);
});

for (const [label, available] of [
    ['fewer than twenty items', items(19)],
    ['no prices far enough apart', items(30, () => 100)],
]) {
    test(`there is no game with ${label}`, () => assert.equal(buildGame(available, 1), undefined));
}

test('the same seed gives the same game whatever order the prices arrive in', () => {
    assert.deepEqual(buildGame(items(40).reverse(), 42), buildGame(items(40), 42));
    assert.notDeepEqual(buildGame(items(40), 43), buildGame(items(40), 42));
});
