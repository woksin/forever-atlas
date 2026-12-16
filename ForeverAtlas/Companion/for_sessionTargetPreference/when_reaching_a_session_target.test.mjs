// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { sessionTargetCopper, sessionTargetReached } from '../sessionTargetPreference.ts';

for (const [gained, input, reached] of [
    [100_500, '10.05', true],
    [100_501, '10,05', true],
    [100_499, '10.05', false],
    [null, '10.05', false],
    [100_500, '', false],
    [100_500, '0', false],
    [100_500, '-1', false],
    [100_500, '1.00001', false],
]) {
    test(`target ${JSON.stringify(input)} with ${gained} copper gained`, () => {
        assert.equal(sessionTargetReached(gained, sessionTargetCopper(input)), reached);
    });
}
