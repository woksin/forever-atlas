// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { parseCraftMaterials } from '../parseCraftMaterials.ts';

for (const price of ['1,25g20s', '1.25g20s']) {
    test(`${price} works as a price for one item`, () => {
        assert.deepEqual(parseCraftMaterials(`4 x 12s Mageweave Cloth\r\n\r\n  2 X ${price} Another Material  \r\n3 x 0c Free Material`), { copper: 33_800n });
    });
}

test('blank lines mean the customer brings everything', () => {
    assert.deepEqual(parseCraftMaterials('  \n  '), { copper: 0n });
});

test('unreadable lines are reported by line number without a partial total', () => {
    const lines = [
        '2 x 12s Cloth', '',
        '0 x 1g Cloth', '10001 x 1g Cloth', '-1 x 1g Cloth', '1,5 x 1g Cloth',
        '2 x -1g Cloth', '2 x 0.1c Cloth', '2 x 999999999k Cloth',
        '2 x 1g 20s Cloth', '2 x 1g', '2 1g Cloth',
    ];
    assert.deepEqual(parseCraftMaterials(lines.join('\n')), { unreadLines: [3, 4, 5, 6, 7, 8, 9, 10, 11, 12] });
});
