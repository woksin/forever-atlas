// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['place-note-added', 'en', 'Place note in “{label}” added'],
    ['place-note-edited', 'en', 'Place note in “{label}” edited'],
    ['place-note-removed', 'en', 'Place note in “{label}” removed'],
    ['place-note-restored', 'en', 'Place note in “{label}” restored'],
    ['place-note-added', undefined, 'Place note in “{label}” added'],
    ['place-note-added', 'nb', 'Stedsnotatet i «{label}» ble lagt til'],
    ['place-note-edited', 'nb', 'Stedsnotatet i «{label}» ble endret'],
    ['place-note-removed', 'nb', 'Stedsnotatet i «{label}» ble fjernet'],
    ['place-note-restored', 'nb', 'Stedsnotatet i «{label}» ble gjenopprettet'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
