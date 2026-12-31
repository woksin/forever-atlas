// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { bestUseNoteText } from '../bestUseNoteText.ts';

const serverKeys = [...readFileSync(new URL('../BestUseNotes.cs', import.meta.url), 'utf8').matchAll(/"(best-use\.[a-z0-9.-]+)"/g)].map(([, key]) => key).sort();

for (const locale of ['en', 'nb']) {
    test(`covers exactly the server keys in ${locale}`, () => {
        assert.notEqual(serverKeys.length, 0);
        assert.deepEqual(Object.keys(bestUseNoteText.forLocale(locale)).sort(), serverKeys);
    });
}
