// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { maxSpare, maxSteps, parseClock, parseMinutes, parseSteps, planBackwards } from '../beReady.ts';

const plan = (start, spare, text) => planBackwards(parseClock(start), spare, parseSteps(text).steps);
const shown = moment => `${moment.clock}${moment.dayBefore ? ' -1' : ''}`;

for (const [evening, start, spare, text, logIn, steps, spareAt] of [
    ['an ordinary evening', '20:00', 10, 'Repair, 10\nTravel, 15\n\nBuffs, 20', '19:05', ['19:05', '19:15', '19:30'], '19:50'],
    ['crossing midnight', '00:20', 10, 'Repair, 30\nTravel, 15', '23:25 -1', ['23:25 -1', '23:55 -1'], '00:10'],
    ['no spare time', '20:00', 0, 'Repair, 10', '19:50', ['19:50'], undefined],
]) {
    test(evening, () => {
        const result = plan(start, spare, text);
        assert.equal(shown(result.logIn), logIn);
        assert.deepEqual(result.steps.map(step => shown(step.at)), steps);
        assert.equal(result.spare && shown(result.spare.at), spareAt);
    });
}

test('the last comma separates the minutes from the name', () =>
    assert.deepEqual(parseSteps('Buffs, food and flasks, 20').steps, [{ name: 'Buffs, food and flasks', minutes: 20 }]));

test('a line that cannot be read is named by its number, counting empty lines', () =>
    assert.deepEqual(parseSteps('Repair, 10\n\nTravel\n, 5\nBuffs, 0\nFood, 601\nWait, 1.5').unread, [3, 4, 5, 6, 7]));

test('empty input has no steps and nothing to correct', () =>
    assert.deepEqual(parseSteps(' \n\n'), { steps: [], unread: [], tooMany: false }));

test('the page takes a limited number of steps', () => {
    const lines = count => Array.from({ length: count }, () => 'Step, 600').join('\n');
    assert.equal(parseSteps(lines(maxSteps)).tooMany, false);
    assert.equal(parseSteps(lines(maxSteps + 1)).tooMany, true);
});

test('the plan stays under 24 hours', () => {
    const steps = [{ name: 'Wait', minutes: 600 }, { name: 'Wait', minutes: 600 }];
    assert.equal(shown(planBackwards(1200, 239, steps).logIn), '20:01 -1');
    assert.equal(planBackwards(1200, maxSpare, steps), undefined);
});

for (const [text, minutes] of [['00:00', 0], ['7:05', 425], ['23:59', 1439], ['24:00', undefined], ['19.00', undefined], ['', undefined]]) {
    test(`the time '${text}' reads as ${minutes}`, () => assert.equal(parseClock(text), minutes));
}

for (const [text, minutes] of [['0', 0], ['240', 240], ['241', undefined], ['-1', undefined], ['', undefined]]) {
    test(`spare minutes '${text}' reads as ${minutes}`, () => assert.equal(parseMinutes(text, 0, maxSpare), minutes));
}
