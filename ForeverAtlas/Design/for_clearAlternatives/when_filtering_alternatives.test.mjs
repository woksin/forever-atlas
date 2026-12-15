// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { clearAlternatives, minimumAlternativeGain } from '../clearAlternatives.ts';

const keys = (items) => items.map(item => item.key);

test('only alternatives that beat the headline by the minimum gain are kept', () => {
    const candidates = [
        { key: 'much', value: 1200 },
        { key: 'exact', value: 1000 * (1 + minimumAlternativeGain) },
        { key: 'barely', value: 1050 },
        { key: 'equal', value: 1000 },
        { key: 'worse', value: 500 },
    ];
    assert.deepEqual(keys(clearAlternatives(1000, candidates)), ['much', 'exact']);
});

test('an alternative known to be infeasible at the held quantity is dropped, an unknown one is kept', () => {
    const candidates = [{ key: 'infeasible', value: 5000, feasible: false }, { key: 'unknown', value: 5000 }];
    assert.deepEqual(keys(clearAlternatives(1000, candidates)), ['unknown']);
});

test('values that are not known give no invented gain', () => {
    const candidates = [{ key: 'none' }, { key: 'null', value: null }];
    assert.deepEqual(clearAlternatives(1000, candidates), []);
    assert.deepEqual(clearAlternatives(undefined, [{ key: 'a', value: 9999 }]), []);
});

test('a negative headline needs the gain relative to its size', () => {
    assert.deepEqual(keys(clearAlternatives(-1000, [{ key: 'a', value: -950 }, { key: 'b', value: -800 }])), ['b']);
});
