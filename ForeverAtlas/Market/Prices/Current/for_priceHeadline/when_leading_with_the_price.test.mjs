// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { priceBasis, priceHeadline } from '../priceHeadline.ts';

for (const [name, price, kind, copper] of [
    ['the market middle leads', { referenceCopper: 500, askCopper: 400 }, 'reference', 500],
    ['the ask stands in without a middle', { referenceCopper: null, askCopper: 400 }, 'ask', 400],
    ['nothing is invented', { referenceCopper: null, askCopper: null }, 'none', undefined],
]) {
    test(`headline: ${name}`, () => {
        const headline = priceHeadline(price);
        assert.equal(headline.kind, kind);
        assert.equal(headline.copper, copper);
    });
}

for (const [name, price, expected] of [
    ['fixture is an example', { isFixture: true, factType: 'observed' }, 'example'],
    ['observed is a scan', { isFixture: false, factType: 'observed' }, 'scan'],
    ['other sources say so', { isFixture: false, factType: 'community' }, 'other'],
]) {
    test(`basis: ${name}`, () => {
        assert.equal(priceBasis({ ...price, observedAt: 'x' }).kind, expected);
    });
}
