// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { hasListingValue } from '../hasListingValue.ts';

test('rows without an estimate give nothing to show', () => {
    assert.equal(hasListingValue([{}, { sellThroughValue: null }, { sellThroughValue: { expectedCopper: null } }]), false);
});

test('one estimate, even zero, is enough', () => {
    assert.equal(hasListingValue([{}, { sellThroughValue: { expectedCopper: 0 } }]), true);
});
