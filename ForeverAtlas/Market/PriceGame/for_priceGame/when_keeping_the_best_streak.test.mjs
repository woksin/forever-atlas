// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { readBestStreak, writeBestStreak } from '../bestStreakStorage.ts';

const unavailable = () => { throw new Error('storage is unavailable'); };

for (const [stored, expected] of [['4', 4], [null, 0], ['four', 0], ['-3', 0], ['2.5', 0], ['{"best":4}', 0], ['Infinity', 0]]) {
    test(`a stored value of ${stored} reads as ${expected}`, () => {
        assert.equal(readBestStreak({ getItem: () => stored }), expected);
    });
}

test('unavailable storage neither breaks reading nor writing', () => {
    assert.equal(readBestStreak({ getItem: unavailable }), 0);
    assert.doesNotThrow(() => writeBestStreak(3, { setItem: unavailable }));
});
