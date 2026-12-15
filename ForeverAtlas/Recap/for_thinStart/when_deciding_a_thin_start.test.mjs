// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { showBestBesideThin } from '../thinStart.ts';

test('a period with fewer than three samples shows the best week', () => {
    assert.equal(showBestBesideThin({ count: 2 }, { count: 9 }), true);
    assert.equal(showBestBesideThin(undefined, { count: 9 }), true);
});

test('a period with three samples is not thin', () => {
    assert.equal(showBestBesideThin({ count: 3 }, { count: 9 }), false);
});

test('nothing is shown when there is no best or the best is itself thin', () => {
    assert.equal(showBestBesideThin({ count: 1 }, undefined), false);
    assert.equal(showBestBesideThin({ count: 1 }, { count: 2 }), false);
});
