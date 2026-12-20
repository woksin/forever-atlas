// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { aggregateRhythm } from '../rhythm.ts';

const now = new Date(2026, 0, 31, 12);
const mondayReceipt = (day, hour, coinCopper) => ({
    startedAt: new Date(2026, 0, day, hour),
    endedAt: new Date(2026, 0, day, hour + 1),
    coinCopper,
});

test('splits elapsed minutes at local midnight and keeps outcomes on the closing day', () => {
    const { days, hours } = aggregateRhythm([{
        startedAt: new Date(2026, 0, 5, 23, 45), endedAt: new Date(2026, 0, 6, 0, 30),
        coinCopper: -100, xpDelta: 250, deaths: 0,
    }], now);

    assert.deepEqual(days.filter(day => day.minutes > 0), [
        { date: new Date(2026, 0, 5), minutes: 15 },
        { date: new Date(2026, 0, 6), minutes: 30, coinCopper: -100n, xpDelta: 250n, deaths: 0n },
    ]);
    assert.equal(hours.find(bucket => bucket.day === 0 && bucket.hour === 23).minutes, 15);
    assert.equal(hours.find(bucket => bucket.day === 1 && bucket.hour === 0).minutes, 30);
});

test('does not report a rate for an hour with only two receipts', () => {
    const { hours, bestEvening } = aggregateRhythm([mondayReceipt(5, 20, 100), mondayReceipt(12, 20, 200)], now);

    assert.equal(hours.find(bucket => bucket.day === 0 && bucket.hour === 20).medianCopperPerHour, undefined);
    assert.equal(bestEvening, undefined);
});

test('counts minutes from receipts without coin without using them as rate samples', () => {
    const receipts = [mondayReceipt(5, 20, 100), mondayReceipt(12, 20, 200), mondayReceipt(19, 20, null)];
    const { hours } = aggregateRhythm(receipts, now);
    const bucket = hours.find(bucket => bucket.day === 0 && bucket.hour === 20);

    assert.equal(bucket.minutes, 180);
    assert.equal(bucket.medianCopperPerHour, undefined);
});

test('chooses the highest median and breaks a tie in calendar order', () => {
    const receipts = [
        ...[100, 600, 800].map((coin, index) => mondayReceipt(5 + 7 * index, 21, coin)),
        ...[500, 600, 700].map((coin, index) => mondayReceipt(5 + 7 * index, 20, coin)),
        ...[400, 500, 5000].map((coin, index) => mondayReceipt(5 + 7 * index, 19, coin)),
    ];
    const { bestEvening } = aggregateRhythm(receipts, now);

    assert.deepEqual(bestEvening, { day: 0, hour: 20, minutes: 180, medianCopperPerHour: 600 });
});
