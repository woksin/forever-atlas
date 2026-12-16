// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { countLiveListings, reviewListingCap } from '../listingCap.ts';

const listing = (characterId, itemId, quantity) => ({ listing: { characterId, itemId, quantity } });
const counts = countLiveListings([
    listing('main', 1, 20),
    listing('alt-1', 1, 1),
    listing('alt-2', 1, 3),
    listing('alt-2', 2, 5),
]);

test('does not change advice when there is no cap', () => {
    assert.equal(reviewListingCap(undefined, 1, counts), undefined);
});

for (const [stage, cap, holdBack] of [['under', 4, false], ['at', 3, true], ['over', 2, true]]) {
    test(`reviews a further post ${stage} the cap using listings for the item across characters`, () => {
        assert.deepEqual(reviewListingCap(cap, 1, counts), { cap, live: 3, holdBack });
    });
}

test('holds back the first listing when the cap is zero', () => {
    assert.deepEqual(reviewListingCap(0, 3, counts), { cap: 0, live: 0, holdBack: true });
});

for (const [cap, holdBack] of [[2, false], [0, true]]) {
    test(`does not claim a live count when the feed is unavailable and the cap is ${cap}`, () => {
        assert.deepEqual(reviewListingCap(cap, 1), { cap, live: undefined, holdBack });
    });
}
