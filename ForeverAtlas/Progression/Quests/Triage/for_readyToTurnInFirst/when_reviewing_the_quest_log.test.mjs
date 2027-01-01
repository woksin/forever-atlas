// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { test } from 'node:test';
import { readyToTurnInFirst } from '../readyToTurnInFirst.ts';

test('puts ready quests first, preserving log order within both groups', () => {
    const entries = [
        { id: 1 }, { id: 2, ready: true }, { id: 3, ready: false },
        { id: 4, ready: true }, { id: 5, ready: null },
    ];
    assert.deepEqual(readyToTurnInFirst(entries).map(entry => entry.id), [2, 4, 1, 3, 5]);
});
