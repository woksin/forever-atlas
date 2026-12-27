// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { test } from 'node:test';
import { coins } from '../coins.ts';

for (const [copper, expected] of [[0, '0c'], [500, '5s'], [10003, '1g 3c'], [123456, '12g 34s 56c'], [-32560, '−3g 25s 60c'], [12345678901234567890n, '1,234,567,890,123,456g 78s 90c']]) {
    test(`${copper} copper is written ${expected}`, () => assert.equal(coins(copper, 'en-US'), expected));
}
