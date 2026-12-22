// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { compareLevelSplits } from '../levelSplits.ts';

const split = (level, playedSeconds, flags = {}) => ({ level, playedSeconds, isCurrent: false, isEstimate: false, ...flags });
const character = (id, ...timeline) => ({ id, timeline });

test('uses the fastest completed split per level and compares only completed times', () => {
    const { best, total, columns: [first, second] } = compareLevelSplits([
        character('first', split(1, 60), split(2, 150), split(3, 10, { isCurrent: true })),
        character('second', split(1, 100), split(2, 120), split(3, 200)),
    ]);

    assert.deepEqual(Array.from(best.values(), entry => entry.playedSeconds), [60, 120, 200]);
    assert.deepEqual(total, { kind: 'complete', seconds: 380 });
    assert.equal(first.entries.get(3).playedSeconds, 10);
    assert.deepEqual([...first.levelDeltas], [[1, 0], [2, 30]]);
    assert.deepEqual([...second.levelDeltas], [[1, 40], [2, 0], [3, 0]]);
    assert.deepEqual([first.saving, second.saving], [30, 40]);
});

test('reports the first missing level rather than a partial total', () => {
    const { levels, total, columns: [first, second] } = compareLevelSplits([
        character('first', ...Array.from({ length: 11 }, (_, index) => split(index + 1, 60)), split(13, 120)),
        character('second', split(13, undefined, { isCurrent: true })),
    ]);

    assert.deepEqual(levels.slice(-3), [11, 12, 13]);
    assert.deepEqual(total, { kind: 'unknown', level: 12 });
    assert.equal(first.saving, 0);
    assert.equal(second.saving, undefined);
});

test('accepts a faster estimate but leaves out characters with only estimated splits', () => {
    const { best, columns } = compareLevelSplits([
        character('mixed', split(1, 60), split(2, 90, { isEstimate: true })),
        character('measured', split(1, 60, { isEstimate: true }), split(2, 120)),
        character('only-estimates', split(1, 40, { isEstimate: true }), split(2, 70, { isEstimate: true }), split(3, 1, { isCurrent: true })),
    ]);

    assert.deepEqual(columns.map(column => column.id), ['mixed', 'measured']);
    assert.deepEqual(Array.from(best.values(), entry => [entry.playedSeconds, entry.isEstimate]), [[60, false], [90, true]]);
    assert.equal(columns[1].saving, 30);
});

test('shows a faster friend and their later levels without changing your best, total or saving', () => {
    const rows = [character('first', split(1, 60), split(2, 150)), character('second', split(1, 80), split(2, 100))];
    const original = compareLevelSplits(rows);
    const fasterSplit = { level: 1, seconds: 20, estimated: true };
    const laterSplit = { level: 4, seconds: 60, estimated: false };
    const { best, columns, levels, total, friendColumns: [friend] } = compareLevelSplits(rows, [
        { version: 1, nickname: 'Runner', levels: [fasterSplit, laterSplit] },
    ]);

    assert.deepEqual({ best, columns, total }, { best: original.best, columns: original.columns, total: original.total });
    assert.deepEqual(levels, [1, 2, 4]);
    assert.deepEqual([...friend.entries.values()], [fasterSplit, laterSplit]);
    assert.deepEqual([...friend.levelDeltas], [[1, -40]]);
});
