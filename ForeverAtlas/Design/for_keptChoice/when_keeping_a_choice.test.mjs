// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { keptChoice } from '../keptChoice.ts';

test('a choice that still exists is kept, even when the list is reordered', () => {
    assert.deepEqual(keptChoice('b', ['c', 'b', 'a'], 'all', true), { value: 'b' });
});

test('a choice missing from loaded data falls back and says which choice was lost', () => {
    assert.deepEqual(keptChoice('gone', ['a'], 'all', true), { value: 'all', lost: 'gone' });
});

test('while data is still loading the fallback is not reported as a lost choice', () => {
    assert.deepEqual(keptChoice('b', [], 'all', false), { value: 'all', lost: undefined });
});

test('no choice means the fallback without a note', () => {
    assert.deepEqual(keptChoice(null, ['a'], 'all', true), { value: 'all' });
});
