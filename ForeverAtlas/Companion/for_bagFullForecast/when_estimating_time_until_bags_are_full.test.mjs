// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { forecastBagsFull } from '../bagFullForecast.ts';

const now = new Date('2026-12-16T15:30:00Z');
const observedAt = new Date('2026-12-16T15:20:00Z');
const reading = freeSlots => ({
    observedAt,
    slots: {
        complete: true,
        containers: [
            { id: 0, slots: 16, freeSlots },
            { id: 1, slots: 10, freeSlots: 8, bagFamily: 32 },
            { id: 2, slots: 8, freeSlots: 0, bagSubclass: 0 },
            { id: 3, slots: 0 },
            { id: 4, slots: 0 },
            { id: -2, slots: 8, freeSlots: 5 },
        ],
    },
});
const loot = [{ itemId: 1, quantity: 10 }, { itemId: 1, quantity: 2 }, { itemId: 2, quantity: 3 }];

test('estimates whole minutes from general slots and distinct item types, retaining the reading time', () => {
    assert.deepEqual(forecastBagsFull(reading(3), loot, 300, now), { minutes: 8, observedAt });
});

for (const [reason, bags, sessionLoot] of [
    ['no bag reading', undefined, loot],
    ['unknown free slots', reading(undefined), loot],
    ['no recorded loot', reading(3), []],
]) {
    test(`the estimate is unknown with ${reason}`, () => {
        assert.equal(forecastBagsFull(bags, sessionLoot, 300, now), undefined);
    });
}

test('zero free general slots means full despite space in the specialty bag and keyring', () => {
    assert.deepEqual(forecastBagsFull(reading(0), loot, 300, now), { minutes: 0, observedAt });
});
