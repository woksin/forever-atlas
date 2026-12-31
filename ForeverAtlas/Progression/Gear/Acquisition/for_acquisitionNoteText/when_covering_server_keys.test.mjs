// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { acquisitionNoteText, acquisitionValueKinds } from '../acquisitionNoteText.ts';

const server = readFileSync(new URL('../AcquisitionNotes.cs', import.meta.url), 'utf8');
const serverKeys = [...server.matchAll(/"(acquisition\.[a-z0-9.-]+)"/g)].map(([, key]) => key).sort();
const positions = template => [...template.matchAll(/\{(\d+)\}/g)].map(([, position]) => position).sort();

for (const locale of ['en', 'nb']) {
    test(`covers exactly the server keys in ${locale}`, () => {
        assert.notEqual(serverKeys.length, 0);
        assert.deepEqual(Object.keys(acquisitionNoteText.forLocale(locale)).sort(), serverKeys);
    });
}

test('note value positions agree across languages and with the formatters', () => {
    const en = acquisitionNoteText.forLocale('en');
    const nb = acquisitionNoteText.forLocale('nb');
    for (const key of serverKeys) assert.deepEqual(positions(nb[key]), positions(en[key]), key);
    for (const [key, kinds] of Object.entries(acquisitionValueKinds)) {
        assert.ok(Object.hasOwn(en, key), key);
        kinds.forEach((kind, position) => {
            if (kind) assert.ok(positions(en[key]).includes(String(position)), `${key} value ${position}`);
        });
    }
});
