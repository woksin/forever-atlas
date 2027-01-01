// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { activeSellFilters } from '../activeSellFilters.ts';

for (const [filters, count] of [
    [['', '', '', '  '], 0],
    [['character', '0', 'bags', ' 2589 '], 4],
    [['', 'hold', '', 'Linen'], 2],
]) {
    test(`counts ${count} active sell filters`, () => assert.equal(activeSellFilters(...filters), count));
}
