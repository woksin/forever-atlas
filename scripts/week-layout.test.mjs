import assert from 'node:assert/strict';
import test from 'node:test';
import { proposeSchedule, quietBlocks } from '../ForeverAtlas/Agenda/Week/goalSchedule.ts';
import { planProgress } from '../ForeverAtlas/Workshop/Production/Listing/planProgress.ts';

const dates = ['2026-01-05']; // Monday
const input = { dates, now: 0, windows: [{ weekday: 1, startMinute: 0, minutes: 90 }], taken: [] };
const task = (id, index, extra = {}) => ({ id, index, minutes: 30, finished: false, dependsOn: [], plannedMinutes: 0, ...extra });

test('stable rank breaks ties regardless of input enumeration', () => {
    const goals = [task('b', 1), task('a', 0)];
    const layout = proposeSchedule({ ...input, goals });
    assert.deepEqual(layout, proposeSchedule({ ...input, goals: goals.toReversed() }));
    assert.deepEqual(layout.map(row => row.blocks[0].startMinute), [0, 30]);
});

test('expiry, readiness, overnight quiet hours and existing blocks bound free time', () => {
    const quiet = quietBlocks(dates, { quietEnabled: true, daysMask: 1, startMinute: 1380, endMinute: 20 });
    const taken = [...quiet, { day: dates[0], startMinute: 30, minutes: 10 }];
    const goals = [task('later', 0, { notBefore: 51 }), task('urgent', 1, { deadline: 45, expires: 45 })];
    const [urgent, later] = proposeSchedule({ ...input, taken, goals });
    assert.deepEqual(urgent.blocks.map(b => [b.startMinute, b.minutes]), [[20, 10], [40, 5]]);
    assert.equal(urgent.missingMinutes, 15);
    assert.equal(later.blocks[0].startMinute, 55);
});

test('only unchecked Workshop checklist lines consume time', () => {
    const plan = { shopping: [{}], transfers: [{}], craftSteps: [{}, {}] };
    assert.equal(planProgress({ snapshot: { plan }, completedSteps: [0, 2] }).minutes, 15);
});
