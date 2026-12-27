// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { test } from 'node:test';
import { levelRanges } from '../levelRanges.ts';

for (const [levels, expected] of [[[], ''], [[5], '5'], [[2, 3, 4, 7], '2–4, 7'], [[9, 8, 8, 1], '1, 8–9']]) {
    test(`levels ${levels.join(' ') || 'none'} read "${expected}"`, () => assert.equal(levelRanges(levels, String), expected));
}
