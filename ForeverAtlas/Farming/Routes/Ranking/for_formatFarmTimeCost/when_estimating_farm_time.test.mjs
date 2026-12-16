// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { formatFarmTimeCost } from '../formatFarmTimeCost.ts';

const text = { range: '{fastHours}|{calmHours}|{route}', estimate: '{hours}|{route}', noRate: 'unrated' };
const route = (rank, name, estimateCopperPerHour, paceRange) => ({ rank, name, estimateCopperPerHour, paceRange });
const pace = (calmCopperPerHour, normalCopperPerHour, fastCopperPerHour) => ({ calmCopperPerHour, normalCopperPerHour, fastCopperPerHour });

for (const [name, routes, locale, expected] of [
    ['uses Fast to Calm on the best-ranked route, with localized decimals', [
        route(2, 'Other route', 90000), route(1, 'Ashenvale', 30000, pace(20000, 30000, 40000)),
    ], 'nb-NO', '2,5|5|Ashenvale'],
    ['uses the estimate when pace is unavailable', [route(1, 'Ashenvale', 40000)], 'en-US', '2.5|Ashenvale'],
    ['uses the estimate when the Calm pace cannot divide a cost', [route(1, 'Ashenvale', 40000, pace(0, 30000, 40000))], 'en-US', '2.5|Ashenvale'],
    ['skips an unrated route in favor of the next ranked route', [route(1, 'Unrated route', 0), route(2, 'Ashenvale', 40000)], 'en-US', '2.5|Ashenvale'],
    ['reports no rate when there are no routes', [], 'en-US', text.noRate],
    ['reports no rate when none is usable', [route(1, 'Unrated route', 0), route(2, 'Other route', Number.NaN)], 'en-US', text.noRate],
]) {
    test(name, () => assert.equal(formatFarmTimeCost(100000, routes, text, locale), expected));
}

test('does not round a small positive cost down to zero hours', () => {
    assert.equal(formatFarmTimeCost(400, [route(1, 'Ashenvale', 40000)], text, 'en-US'), '0.01|Ashenvale');
});
