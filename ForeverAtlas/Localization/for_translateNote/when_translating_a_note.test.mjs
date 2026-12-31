// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { formatNoteValues, translateNote } from '../translateNote.ts';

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

const formats = { copper: value => `${Number(value) / 10000}g`, time: value => new Date(value).toISOString(), activity: () => undefined };

test('words raw values with the page formatters', () => {
    assert.equal(translateNote(formatNoteValues(note('a.level', ['32', '20000']), { 'a.level': [undefined, 'copper'] }, formats), catalog), 'Observert 2g, krever 32.');
});

for (const [condition, kind, value] of [
    ['an amount is not a whole number', 'copper', 'unknown'],
    ['a time cannot be read', 'time', 'unknown'],
    ['the page has no wording for a value', 'activity', 'gone'],
    ['the page has no formatter for a value', 'unregistered', 'raw-key'],
]) {
    test(`shows the server's English text when ${condition}`, () => {
        assert.equal(translateNote(formatNoteValues(note('a.level', ['32', value]), { 'a.level': [undefined, kind] }, formats), catalog), 'English sentence');
    });
}
