// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { classicRouteXp } from '../classicRouteXp.ts';

for (const [description, level, minimum, maximum, expected] of [
    ['no observed level', null, 20, 25, 'unknown'],
    ['no recorded range', 25, undefined, undefined, 'unknown'],
    ['outside Classic Era levels', 61, 51, 52, 'unknown'],
    ['level 5 has no grey creatures', 5, 1, 5, 'givesXp'],
    ['every creature is above the grey level', 20, 14, 20, 'givesXp'],
    ['the range spans the grey level', 20, 13, 20, 'partlyGrey'],
    ['the whole range is grey at level 39', 39, 20, 31, 'noXp'],
    ['the formula changes at level 40', 40, 32, 32, 'givesXp'],
    ['level 59 has a grey level of 47', 59, 47, 48, 'partlyGrey'],
    ['level 60 has a grey level of 51', 60, 48, 51, 'noXp'],
    ['level 60 can still flag a mixed range', 60, 51, 52, 'partlyGrey'],
]) {
    test(description, () => {
        assert.equal(classicRouteXp(level, minimum, maximum), expected);
    });
}
