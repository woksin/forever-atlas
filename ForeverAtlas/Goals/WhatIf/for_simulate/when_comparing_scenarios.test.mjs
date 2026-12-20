// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { day, saleRange, simulate } from '../simulate.ts';

const asOf = new Date('2031-06-01T00:00:00Z');
const dates = { projectedFrom: new Date(+asOf + 4 * day), projectedTo: new Date(+asOf + 8 * day) };
const baseline = {
    asOf, observedHoursPerWeek: 7, activities: [{ activity: 0, lowCopperPerHour: 2000, highCopperPerHour: 4000 }],
    levels: [{ lowPlayedSeconds: 4 * 3600, highPlayedSeconds: 8 * 3600 }],
    professions: [dates],
    treeGoals: [dates, { ...dates, goldGoalId: 'gold' }],
    goldGoals: [{ id: 'gold', remainingCopper: 40_000, lowCopperPerDay: 5000, highCopperPerDay: 10_000, ...dates }],
};
const finish = (low, high) => ({ low: +asOf + low * day, high: +asOf + high * day });

test('doubling weekly hours halves the remaining duration of time-based projections', () => {
    const scenario = simulate(baseline, { hours: 14 });
    assert.deepEqual(scenario.level, [finish(2, 4)]);
    assert.deepEqual(scenario.profession, [finish(2, 4)]);
    assert.deepEqual(scenario.tree, [finish(2, 4), finish(2, 4)]);
});

test('missing pace remains unknown, including unmeasured activities and an unavailable selected item', () => {
    const scenario = simulate({ ...baseline, professions: [{}], observedHoursPerWeek: undefined }, { hours: 14 });
    assert.deepEqual(scenario.profession, [undefined]);
    assert.deepEqual(scenario.tree, [undefined, undefined]);
    assert.equal(simulate(baseline, { mix: [50, 50, 0, 0] }).gold[0].finish, undefined);
    assert.equal(simulate(baseline, {}, saleRange([99], [])).gold[0].remaining, undefined);
});

test('a sale reduces remaining gold by its low-to-high proceeds, while a purchase adds to it', () => {
    const sale = saleRange([11, 22], [{ itemId: 11, lowCopper: 2000, highCopper: 5000 },
        { itemId: 22, lowCopper: 3000, highCopper: 5000 }]);
    const scenario = simulate(baseline, { purchaseGold: 0.1 }, sale);
    assert.deepEqual(scenario.gold[0], { remaining: { low: 31_000, high: 36_000 }, finish: finish(3.1, 7.2) });
});

test('an explicit activity mix estimates gold using observed hourly bounds', () => {
    assert.deepEqual(simulate(baseline, { mix: [100, 0, 0, 0] }).gold[0].finish, finish(10, 20));
});

test('untouched knobs preserve the supplied goal dates', () => {
    const unchanged = { hours: 7, purchaseGold: 0, saleIds: [] };
    assert.deepEqual(simulate(baseline, unchanged), simulate(baseline));
    assert.deepEqual(simulate(baseline).tree, [finish(4, 8), finish(4, 8)]);
    assert.deepEqual(simulate(baseline).gold[0].finish, finish(4, 8));
});
