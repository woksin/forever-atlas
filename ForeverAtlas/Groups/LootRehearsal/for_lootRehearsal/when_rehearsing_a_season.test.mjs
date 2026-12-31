// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { rehearse } from '../lootRehearsal.ts';

const setup = { raiders: 20, weeks: 12, dropsPerWeek: 8, lootTable: 60, wishes: 8 };
const byRule = (situation, seed = 1, seasons = 100) => Object.fromEntries(rehearse(situation, seed, seasons).map(outcome => [outcome.rule, outcome]));
const close = (actual, expected) => assert.ok(Math.abs(actual - expected) < 1e-9, `${actual} is not ${expected}`);

test('the same seed gives the same seasons', () => assert.deepEqual(rehearse(setup, 7), rehearse(setup, 7)));
test('another seed gives other seasons', () => assert.notDeepEqual(rehearse(setup, 7), rehearse(setup, 8)));

test('a raider alone wins every wanted drop under every rule', () => {
    for (const outcome of rehearse({ raiders: 1, weeks: 3, dropsPerWeek: 1, lootTable: 1, wishes: 1 }, 1)) {
        close(outcome.most, 1);
        close(outcome.withoutItem, 0);
        close(outcome.gotFirstWish, 1);
        // Won in the first week, and wants nothing more in the other two.
        close(outcome.longestWait, 0);
    }
});

test('two raiders who want the one item both have it after two drops', () => {
    for (const outcome of rehearse({ raiders: 2, weeks: 2, dropsPerWeek: 1, lootTable: 1, wishes: 1 }, 1)) {
        close(outcome.fewest, 1);
        close(outcome.most, 1);
        close(outcome.longestWait, 1);
    }
});

test('one drop leaves all but one raider without', () => {
    for (const outcome of rehearse({ raiders: 5, weeks: 1, dropsPerWeek: 1, lootTable: 1, wishes: 1 }, 1)) close(outcome.withoutItem, 4);
});

test('the longest wait goes first, so fewer end without an item than with rolls', () => {
    const { roll, longestWait } = byRule(setup);
    assert.ok(longestWait.withoutItem <= roll.withoutItem);
    assert.ok(longestWait.longestWait < roll.longestWait);
    assert.ok(longestWait.most < roll.most);
});

test('reserving the first wish gives more raiders their first wish than rolls', () => {
    const { roll, softReserve } = byRule(setup);
    assert.ok(softReserve.gotFirstWish > roll.gotFirstWish);
});

test('with one drop a week, MS+1 is the same as rolling, because the count starts over each week', () => {
    const { roll, msPlusOne } = byRule({ ...setup, dropsPerWeek: 1 });
    assert.deepEqual({ ...msPlusOne, rule: undefined }, { ...roll, rule: undefined });
});

test('within one week, MS+1 gives everyone an item before anyone gets two', () => {
    const { msPlusOne } = byRule({ raiders: 4, weeks: 1, dropsPerWeek: 4, lootTable: 1, wishes: 1 });
    close(msPlusOne.withoutItem, 0);
});
