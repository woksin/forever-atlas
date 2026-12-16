// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { activeSessionSeconds, sessionCopperPerHour } from '../companionSessionRate.ts';

for (const [gained, seconds, expected] of [[null, 60, undefined], [100, 59, undefined], [0, 60, 0], [100, 60, 6000], [1, 96, 38], [1, 288, 12], [-1, 96, -38]]) {
    test(`rate for ${gained} copper after ${seconds} active seconds`, () => {
        assert.equal(sessionCopperPerHour(gained, seconds, 60), expected);
    });
}

test('paused time is not included in active time for the clock or the rate', () => {
    const started = new Date(0);
    const paused = new Date(90_000);
    const now = new Date(150_000);
    assert.equal(activeSessionSeconds(started, paused, 30, now), 60);
});
