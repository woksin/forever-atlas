// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { buildGame, isEarlier, missingMoments, roundsPerGame } from '../dateGame.ts';

const hour = 60 * 60 * 1000;
const moment = (index, isLevel = false, hours = index * 48) => ({
    key: `${isLevel ? 'level' : 'other'}-${index}`, label: `${isLevel ? 'Reached' : 'Visited'} ${index}`,
    at: new Date(Date.UTC(2026, 0, 1) + hours * hour), isLevel,
});
const others = count => Array.from({ length: count }, (_, index) => moment(index));
const levels = count => Array.from({ length: count }, (_, index) => moment(index, true));

for (const [label, moments, expected] of [
    ['nothing', [], 10],
    ['seven other moments', others(7), 3],
    ['ten other moments', others(10), 0],
    ['sixty levels and nothing else', levels(60), 5],
    ['sixty levels and five others', [...levels(60), ...others(5)], 0],
]) {
    test(`${label} leaves ${expected} missing`, () => {
        assert.equal(missingMoments(moments), expected);
        assert.equal(buildGame(moments, 'a') === undefined, expected > 0);
    });
}

test('no round has two levels and no moment is used twice', () => {
    for (let key = 0; key < 20; key++) {
        const rounds = buildGame([...levels(60), ...others(8)], String(key));
        assert.equal(rounds.length, roundsPerGame);
        assert.ok(rounds.every(([first, second]) => !(first.isLevel && second.isLevel)));
        assert.equal(new Set(rounds.flat().map(item => item.key)).size, 2 * roundsPerGame);
    }
});

test('moments in a round are at least a day apart', () => {
    const twoEvenings = [...Array.from({ length: 5 }, (_, index) => moment(index, false, index)), ...Array.from({ length: 5 }, (_, index) => moment(index + 5, false, 72 + index))];
    const rounds = buildGame(twoEvenings, 'a');
    assert.ok(rounds.every(([first, second]) => Math.abs(first.at - second.at) >= 24 * hour));
});

test('moments from one evening give no game', () => {
    assert.equal(buildGame(Array.from({ length: 20 }, (_, index) => moment(index, false, index / 10)), 'a'), undefined);
});

test('moments with the same words never meet', () => {
    const same = Array.from({ length: 12 }, (_, index) => ({ ...moment(index), label: 'Turned in Wanted' }));
    assert.equal(buildGame(same, 'a'), undefined);
});

test('the same key gives the same game', () => {
    assert.deepEqual(buildGame(others(30), 'a'), buildGame(others(30), 'a'));
    assert.notDeepEqual(buildGame(others(30), 'a'), buildGame(others(30), 'b'));
});

test('the earlier moment is recognised from dates and from text', () => {
    assert.ok(isEarlier({ at: '2026-01-01T00:00:00Z' }, { at: new Date('2026-01-02T00:00:00Z') }));
});
