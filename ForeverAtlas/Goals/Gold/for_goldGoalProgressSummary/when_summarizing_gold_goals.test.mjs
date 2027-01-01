// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { goldGoalProgressSummary } from '../goldGoalProgressSummary.ts';

const goal = observedCopper => ({ observedCopper, targetCopper: 100 });

for (const [goals, expected] of [
    [[goal(18)], { count: 1, percent: 18 }],
    [[goal(18), goal(30)], { count: 2, percent: undefined }],
    [[goal(undefined)], { count: 1, percent: undefined }],
    [[], { count: 0, percent: undefined }],
]) {
    test(`summarizes ${goals.length} goals with progress ${expected.percent ?? 'not shown'}`, () => {
        assert.deepEqual(goldGoalProgressSummary(goals), expected);
    });
}
