// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { bossFights, runClock } from '../runTimes.ts';

const at = minute => new Date(Date.UTC(2026, 0, 1, 20, minute));
const mark = (encounterId, phase, minute) => ({ encounterId, name: `Boss ${encounterId}`, phase, at: at(minute).toISOString() });

test('each attempt pairs its own start and end, whatever order the marks arrive in', () => {
    assert.deepEqual(bossFights([mark(1, 'end', 9), mark(1, 'start', 7), mark(1, 'start', 2), mark(1, 'end', 4)]), [
        { encounterId: 1, name: 'Boss 1', startedAt: at(2), endedAt: at(4) },
        { encounterId: 1, name: 'Boss 1', startedAt: at(7), endedAt: at(9) },
    ]);
});

test('a mark without its counterpart keeps the time that is known', () => {
    assert.deepEqual(bossFights([mark(1, 'end', 3), mark(2, 'start', 5), mark(3, 'other', 6)]), [
        { encounterId: 1, name: 'Boss 1', endedAt: at(3) },
        { encounterId: 2, name: 'Boss 2', startedAt: at(5) },
    ]);
});

test('run times read as a clock', () => {
    assert.deepEqual([0, 65, 2040, 3599.6, 3750].map(runClock), ['0:00', '1:05', '34:00', '1:00:00', '1:02:30']);
});
