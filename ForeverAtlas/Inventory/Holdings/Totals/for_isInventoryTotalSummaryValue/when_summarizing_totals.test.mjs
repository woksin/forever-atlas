// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { isInventoryTotalSummaryValue } from '../isInventoryTotalSummaryValue.ts';

for (const column of ['known', 'transferable', 'available']) {
    test(`${column} remains visible at zero, but unknown belongs in details`, () => {
        assert.equal(isInventoryTotalSummaryValue(column, 0), true);
        assert.equal(isInventoryTotalSummaryValue(column, null), false);
    });
}

test('other totals are visible only when non-zero and non-empty', () => {
    for (const [value, expected] of [[0, false], [2, true], ['', false], [' ', false], ['Raid', true], [undefined, false]]) {
        assert.equal(isInventoryTotalSummaryValue('other', value), expected);
    }
});
