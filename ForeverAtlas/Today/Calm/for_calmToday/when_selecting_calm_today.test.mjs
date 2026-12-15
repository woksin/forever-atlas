// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { calmAlertAllowance, selectCalmToday } from '../calmToday.ts';

const now = new Date('2025-01-01T12:00:00Z');
const row = (key, rank, extra = {}) => ({ key, rank, kind: 'craft', eligibility: 'eligible', ...extra });

test('shows the chosen number in rank order and hides the rest with a reason', () => {
    const { visible, hidden } = selectCalmToday([row('c', 3), row('a', 1), row('b', 2), row('d', 4)], 2, now);
    assert.deepEqual(visible.map(r => r.key), ['a', 'b']);
    assert.deepEqual(hidden.map(h => [h.activity.key, h.reason]), [['c', 'beyondLimit'], ['d', 'beyondLimit']]);
});

test('a due reminder and expiring mail stay visible beyond the first slots and come first', () => {
    const rows = [row('a', 1), row('b', 2), row('r', 9, { kind: 'reminder' }),
        row('m', 8, { kind: 'mail-collection', deadline: '2025-01-01T20:00:00Z' }), row('late', 7, { kind: 'mail-collection', deadline: '2025-01-09T00:00:00Z' })];
    const { visible, hidden } = selectCalmToday(rows, 3, now);
    assert.deepEqual(visible.map(r => r.key), ['m', 'r', 'a']);
    assert.deepEqual(hidden.map(h => h.activity.key).sort(), ['b', 'late']);
});

test('blocked and superseded rows are hidden with their own reason, not given a slot', () => {
    const { visible, hidden } = selectCalmToday([row('a', 1, { eligibility: 'blocked' }), row('b', 2, { supersededByKey: 'c' }), row('c', 3)], 5, now);
    assert.deepEqual(visible.map(r => r.key), ['c']);
    assert.deepEqual(hidden.map(h => h.reason), ['blocked', 'superseded']);
});

test('only the reminders the player set notify, and only while the day cap has room', () => {
    const keys = ['reminder:1@x', 'timer:2@x', 'mail:3@x', 'reminder:4@x', 'reminder:5@x'];
    assert.deepEqual(calmAlertAllowance(keys, 0, 2), ['reminder:1@x', 'reminder:4@x']);
    assert.deepEqual(calmAlertAllowance(keys, 2, 2), []);
});
