// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentStepSamples, stepLinePath } from '../stepLinePath.ts';

const day = 24 * 60 * 60 * 1000;

test('uses elapsed time, steps at the next observation, and excludes old and future values', () => {
    const now = 200 * day;
    const samples = recentStepSamples([
        { at: 200 * day, value: 20 }, { at: 198 * day, value: 10 }, { at: 192 * day, value: 0 },
        { at: 109 * day, value: 88 }, { at: 201 * day, value: 99 },
    ], now);
    assert.deepEqual(stepLinePath(samples, 80, 40), {
        path: 'M0,40H60V20H80V0',
        points: [{ at: 192 * day, x: 0, y: 40 }, { at: 198 * day, x: 60, y: 20 }, { at: now, x: 80, y: 0 }],
    });
});

for (const value of [null, undefined, NaN]) {
    test(`starts a new path after a gap (${value})`, () => {
        const samples = recentStepSamples([
            { at: day, value: 10 }, { at: 2 * day, value }, { at: 3 * day, value: 10 },
        ], 3 * day);
        assert.deepEqual(stepLinePath(samples, 80, 40), {
            path: 'M0,20M80,20', points: [{ at: day, x: 0, y: 20 }, { at: 3 * day, x: 80, y: 20 }],
        });
    });
}
