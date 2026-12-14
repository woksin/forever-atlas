// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { chooseHeadline, headlineAlternatives, headlineBasis } from '../headline.ts';

const row = (key, rank, eligibility = 'eligible', supersededByKey) => ({ key, rank, eligibility, supersededByKey });
const rows = [row('c', 3), row('a', 1), row('b', 2, 'blocked'), row('d', 4, 'verify-first'), row('e', 5, 'eligible', 'a')];

test('the top-ranked action leads until another is chosen', () => {
    assert.equal(chooseHeadline(rows, 'a', undefined).key, 'a');
    assert.equal(chooseHeadline(rows, 'a', 'c').key, 'c');
    assert.equal(chooseHeadline(rows, 'a', 'gone').key, 'a');
    assert.equal(chooseHeadline([], undefined, undefined), undefined);
});

test('alternatives skip the headline, blocked and superseded rows in rank order', () => {
    assert.deepEqual(headlineAlternatives(rows, 'a').map(r => r.key), ['c', 'd']);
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
