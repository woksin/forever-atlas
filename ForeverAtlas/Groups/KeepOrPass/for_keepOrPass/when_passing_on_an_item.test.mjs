// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { keepOrPassPath, parseWhole, readTarget, weeksToEvenChance, winnersOutOf100 } from '../keepOrPass.ts';

const next = (dropChance, runsPerWeek, others) => ({ dropChance, runsPerWeek, others });

for (const [label, situation, weeks, expected] of [
    ['one coin flip', next(0.5, 1, 0), 1, 50],
    ['a certain drop shared with one other', next(1, 1, 1), 1, 50],
    ['two weeks of coin flips', next(0.5, 1, 0), 2, 75],
    ['two runs a week count twice', next(0.5, 2, 0), 1, 75],
    ['a certain drop nobody else wants', next(1, 1, 0), 4, 100],
    ['20% shared with one other for 8 weeks', next(0.2, 1, 1), 8, 57],
    ['a tiny chance is never shown as none', next(0.0001, 1, 39), 4, 1],
    ['a near certainty is never shown as certain', next(0.9, 1, 0), 12, 99],
]) test(label, () => assert.equal(winnersOutOf100(situation, weeks), expected));

for (const [situation, expected] of [
    [next(0.5, 1, 0), 1],
    [next(0.2, 1, 1), 7],
    [next(0.2, 3, 1), 3],
    [next(1, 1, 0), 1],
    [next(0.0000001, 1, 39), undefined],
]) test(`even chance for ${JSON.stringify(situation)} takes ${expected} weeks`, () => assert.equal(weeksToEvenChance(situation), expected));

for (const [input, expected] of [['0', 0], [' 39 ', 39], ['40', undefined], ['', undefined], ['1.5', undefined], ['-1', undefined], ['1e1', undefined]])
    test(`'${input}' is read as ${expected}`, () => assert.equal(parseWhole(input, 0, 39), expected));

const read = path => readTarget(new URL(path, 'http://atlas.test').searchParams);

for (const target of [{ itemId: 9408, rank: 1, wearingId: 6679 }, { itemId: 9408, rank: undefined, wearingId: undefined }])
    test(`a link carries ${JSON.stringify(target)}`, () => assert.deepEqual(read(keepOrPassPath(target)), target));

for (const query of ['', '?item=', '?item=0', '?item=Free+gold', '?item=99999999999'])
    test(`'${query}' names no item`, () => assert.equal(read(`/groups/keep-or-pass${query}`), undefined));
