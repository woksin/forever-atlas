// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { sellStockSign } from '../sellStockSign.ts';

test('a shortfall takes precedence over claims', () => {
    for (const deficit of [{ observedDeficit: 2 }, { isEstimate: true, freshDeficit: 2 }]) {
        assert.equal(sellStockSign({ hasClaims: true, isEstimate: false, ...deficit }), 'stockShortfall');
    }
});

test('claims without a shortfall are flagged', () => {
    assert.equal(sellStockSign({ hasClaims: true, isEstimate: false, freshDeficit: 2 }), 'hasClaims');
});

test('there is no sign without claims or a shortfall', () => {
    assert.equal(sellStockSign({ hasClaims: false, isEstimate: false, observedDeficit: 0 }), undefined);
    assert.equal(sellStockSign(), undefined);
});
