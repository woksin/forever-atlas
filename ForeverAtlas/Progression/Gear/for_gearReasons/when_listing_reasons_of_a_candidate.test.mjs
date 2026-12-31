// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { gearReasons } from '../gearReasons.ts';

test('without scores only the reasons beyond missing weights are kept', () => {
    const reasons = [{ key: 'gear.class-restricted' }, { key: 'gear.not-scored-no-weights' }];
    assert.deepEqual(gearReasons(reasons, false), [{ key: 'gear.class-restricted' }]);
});
