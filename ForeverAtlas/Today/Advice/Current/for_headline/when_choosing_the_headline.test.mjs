// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { chooseHeadline, headlineAlternatives, headlineBasis } from '../headline.ts';

const row = (key, rank, eligibility = 'eligible', supersededByKey, gold) => ({ key, rank, eligibility, supersededByKey, gold: gold == null ? null : { midCopper: gold } });
const rows = [row('c', 3, 'eligible', undefined, 2000), row('a', 1, 'eligible', undefined, 1000), row('b', 2, 'blocked', undefined, 9000), row('d', 4, 'verify-first', undefined, 1500),
    row('e', 5, 'eligible', 'a', 9000), row('f', 6, 'eligible', undefined, 1050), row('g', 7)];

test('the top-ranked action leads until another is chosen', () => {
    assert.equal(chooseHeadline(rows, 'a', undefined).key, 'a');
    assert.equal(chooseHeadline(rows, 'a', 'c').key, 'c');
    assert.equal(chooseHeadline(rows, 'a', 'gone').key, 'a');
    assert.equal(chooseHeadline([], undefined, undefined), undefined);
});

test('alternatives are limited to unblocked rows that clearly beat the headline, in rank order', () => {
    assert.deepEqual(headlineAlternatives(rows, rows[1]).map(r => r.key), ['c', 'd']);
});

test('no alternative is shown when none beats the headline or its value is unknown', () => {
    assert.deepEqual(headlineAlternatives(rows, rows[0]), []);
    assert.deepEqual(headlineAlternatives(rows, rows[6]), []);
});

for (const [name, strip, demo, expected] of [
    ['demo data is an example', { hasMarketData: true, marketIsFixture: false, marketDataAt: 'x' }, true, 'example'],
    ['fixture prices are an example', { hasMarketData: true, marketIsFixture: true, marketDataAt: 'x' }, false, 'example'],
    ['a scan names its age', { hasMarketData: true, marketIsFixture: false, marketDataAt: 'x' }, false, 'scan'],
    ['no prices means no scan', { hasMarketData: false, marketIsFixture: false }, false, 'noScan'],
]) {
    test(`basis: ${name}`, () => {
        assert.equal(headlineBasis(strip, demo).kind, expected);
    });
}
