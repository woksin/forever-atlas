// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { absenceEvidence } from '../lastSeen.ts';

for (const [name, price, expected] of [
    ['an item never observed', undefined, { kind: 'never' }],
    ['a listed item needs no explanation', { askCopper: 5, observedAt: 'a' }, { kind: 'listed' }],
    ['an item missing from the scan keeps its last ask', { askCopper: null, observedAt: 's', latestAsk: { copper: 900, observedAt: 'o' } },
        { kind: 'absent', scannedAt: 's', lastSeen: { copper: 900, at: 'o' } }],
    ['an item missing from the scan without any earlier ask', { askCopper: null, observedAt: 's' },
        { kind: 'absent', scannedAt: 's', lastSeen: undefined }],
]) {
    test(`absence: ${name}`, () => assert.deepEqual(absenceEvidence(price), expected));
}
