// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { nearestScreenshotRecord, screenshotSources } from '../screenshotLinks.ts';

const at = minutes => new Date(Date.UTC(2025, 1, 3, 12, minutes));
const records = screenshotSources(
    [{ characterId: 'mage', name: 'A', receipt: { receiptId: 'one', startedAt: at(0), endedAt: at(5) } }],
    [{ characterId: 'mage', run: { id: 'two', name: 'Crypt', enteredAt: at(15), exitedAt: at(20),
        encounters: [{ encounterId: 3, name: 'Guardian', phase: 'end', at: at(18) }] } }],
    [{ notes: [{ id: 'note', createdAt: at(40), inGame: { notedAt: at(25) } }] }],
);

const match = (minute, window, sources = records) => {
    const link = nearestScreenshotRecord(at(minute), sources, window);
    return link && [link.record.kind, link.gap / 60_000];
};

for (const [minute, expected] of [[7, ['session', 2]], [17, ['run', 0]], [18, ['boss', 0]], [26, ['journal', 1]]]) {
    test(`uses the closest available source at minute ${minute}`, () => assert.deepEqual(match(minute, 30), expected));
}

test('uses the earlier of two equally distant records regardless of iteration order', () => {
    for (const sources of [records, [...records].reverse()]) assert.deepEqual(match(10, 5, sources), ['session', 5]);
});

test('leaves a screenshot unmatched when the closest record is outside the chosen window', () => {
    assert.equal(match(10, 4), undefined);
});
