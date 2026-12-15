// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { isFarBelowUsual, skip, walkthrough } from '../sellWalkthrough.ts';

const step = (key, planned, usual) => ({ key, action: 'post', plannedUnitCopper: planned, usualUnitCopper: usual });
const steps = [step('a', 100, 100), step('b', 100, 100), step('c', 100, 100)];
const keys = walk => [walk.current?.key, ...walk.upcoming.map(s => s.key)];

test('the walk follows the advised order and ticking a step advances it', () => {
    assert.deepEqual(keys(walkthrough(steps, new Set(), [])), ['a', 'b', 'c']);
    const walk = walkthrough(steps, new Set(['a']), []);
    assert.deepEqual(keys(walk), ['b', 'c']);
    assert.equal(walk.position, 2);
    assert.equal(walk.total, 3);
});

test('a skipped step moves to the end, and skipping again moves it behind later skips', () => {
    assert.deepEqual(keys(walkthrough(steps, new Set(), ['a'])), ['b', 'c', 'a']);
    assert.deepEqual(keys(walkthrough(steps, new Set(), skip(skip(['a'], 'b'), 'a'))), ['c', 'b', 'a']);
});

test('ticking every step ends the walk; vanished keys are ignored', () => {
    const walk = walkthrough(steps, new Set(['a', 'b', 'c', 'gone']), ['gone']);
    assert.equal(walk.current, undefined);
    assert.equal(walk.position, 3);
});

test('a planned price below 70% of the usual price warns, at 70% it does not, and missing prices never warn', () => {
    assert.equal(isFarBelowUsual(69, 100), true);
    assert.equal(isFarBelowUsual(70, 100), false);
    assert.equal(isFarBelowUsual(undefined, 100), false);
    assert.equal(isFarBelowUsual(10, undefined), false);
    assert.equal(walkthrough([step('x', 10, 100)], new Set(), []).lowPrice, true);
});
