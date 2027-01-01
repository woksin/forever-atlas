// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { orderShortfallLines } from '../orderShortfallLines.ts';

test('short lines appear first, then unknown, then at target, preserving order within each state', () => {
    const lines = ['met', 'unknown', 'short', 'met', 'short', 'unknown'].map((state, index) => ({ state, index }));

    assert.deepEqual(orderShortfallLines(lines).map(line => line.index), [2, 4, 1, 5, 0, 3]);
});
