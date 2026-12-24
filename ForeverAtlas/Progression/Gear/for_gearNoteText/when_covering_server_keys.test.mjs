// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { gearNoteText } from '../gearNoteText.ts';

const serverKeys = ['../Upgrades/GearNotes.cs', '../../Catalog/FixtureCatalog.cs']
    .flatMap(file => [...readFileSync(new URL(file, import.meta.url), 'utf8').matchAll(/"(gear\.[a-z0-9.-]+)"/g)].map(([, key]) => key))
    .sort();

for (const locale of ['en', 'nb']) {
    test(`covers exactly the server keys in ${locale}`, () => {
        assert.notEqual(serverKeys.length, 0);
        assert.deepEqual(Object.keys(gearNoteText.forLocale(locale)).sort(), serverKeys);
    });
}
