// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { translateNote } from '../translateNote.ts';

const note = (key, values = ['32', '20']) => ({ key, text: 'English sentence', values });
const catalog = { 'a.level': 'Observert {1}, krever {0}.' };

test('uses the catalog sentence and fills the values by position', () => {
    assert.equal(translateNote(note('a.level'), catalog), 'Observert 20, krever 32.');
});

for (const [condition, given] of [
    ['the key is unknown', note('a.other')],
    ['the key only names an inherited property', note('toString')],
    ['a value is missing', note('a.level', ['32'])],
]) {
    test(`shows the server's English text when ${condition}`, () => {
        assert.equal(translateNote(given, catalog), 'English sentence');
    });
}
