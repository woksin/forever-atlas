// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { quoteFromDraft } from '../craftQuoteInput.ts';

const draft = { item: '', materials: '', minutes: '', hourly: '', extra: '', offer: '' };
const read = overrides => quoteFromDraft({ ...draft, ...overrides });
const quote = overrides => {
    const result = read(overrides);
    assert.equal(result.state, 'ready');
    return result.quote;
};

for (const minutes of ['20,5', '20.5']) {
    test(`the asking price at ${minutes} minutes is the sum of its parts, with time rounded up`, () => {
        const result = quote({ materials: '4 x 12s Cloth', minutes, hourly: '2c', extra: '1g 1s' });
        assert.equal(result.askingCopper, 14_901n);
        assert.equal(result.materialsCopper, 4_800n);
        assert.equal(result.timeCopper, 1n);
        assert.equal(result.extraCopper, 10_100n);
    });
}

test('an offer alone gives its full value without adding a cost', () => {
    const result = quote({ offer: '1g' });
    assert.equal(result.askingCopper, 0n);
    assert.deepEqual(result.offer, { remainingCopper: 10_000n, belowAsking: false, hourlyCopper: undefined });
});

for (const [offer, remainingCopper, belowAsking, hourlyCopper] of [
    ['0g', -100n, false, -200n],
    ['1s', 0n, true, 0n],
    ['1s1c', 1n, true, 2n],
    ['1s2c', 2n, false, 4n],
]) {
    test(`an offer of ${offer} is compared with both materials and the asking price`, () => {
        const result = quote({ materials: '1 x 1s Cloth', minutes: '30', hourly: '4c', offer });
        assert.equal(result.askingCopper, 102n);
        assert.deepEqual(result.offer, { remainingCopper, belowAsking, hourlyCopper });
    });
}

test('all empty or zero is neutral; zero time does not need a rate', () => {
    assert.deepEqual(read({}), { state: 'empty' });
    assert.deepEqual(read({ minutes: '0', extra: '0g', offer: '0c' }), { state: 'empty' });
    assert.deepEqual(read({ minutes: '1', hourly: '0g' }), { state: 'empty' });
});

test('missing required amounts, invalid amounts and bad lines withhold the quote', () => {
    for (const [field, values] of [
        ['minutes', ['-1', '601', '0.0000000001']],
        ['hourly', ['', '-1g']],
        ['extra', ['-1g']],
        ['offer', ['-1g']],
    ]) {
        for (const value of values) {
            assert.deepEqual(read({ minutes: '1', hourly: '1g', [field]: value }), { state: 'invalid', fields: [field], unreadLines: [] });
        }
    }
    assert.deepEqual(read({ materials: '1 x 12s Cloth\nwrong', extra: '1g' }), { state: 'invalid', fields: [], unreadLines: [2] });
});

test('totals beyond the safe copper limit are withheld, including after rounding up', () => {
    assert.equal(quote({ materials: '1 x 900719925k474g9s91c Cloth' }).askingCopper, 9_007_199_254_740_991n);
    for (const extra of [{ extra: '1c' }, { minutes: '1', hourly: '1c' }]) {
        assert.deepEqual(read({ materials: '1 x 900719925k474g9s91c Cloth', ...extra }), { state: 'tooLarge' });
    }
    assert.deepEqual(read({ materials: '10000 x 900719925k Cloth' }), { state: 'tooLarge' });
});
