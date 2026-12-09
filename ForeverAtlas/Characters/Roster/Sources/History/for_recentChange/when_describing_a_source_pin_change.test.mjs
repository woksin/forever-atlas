// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['section-source-pin-set-gold', 'en', 'Pinned {label} for {owner} · Gold'],
    ['section-source-pin-set-professions', 'en', 'Pinned {label} for {owner} · Professions'],
    ['section-source-pin-set-bags', undefined, 'Pinned {label} for {owner} · Bags'],
    ['section-source-pin-cleared-bank', 'en', 'Cleared the {label} pin for {owner} · Bank'],
    ['section-source-pin-set-professions', 'nb', 'Festet {label} for {owner} · Yrker'],
    ['section-source-pin-cleared-bags', 'nb', 'Fjernet festet kilde {label} for {owner} · Vesker'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
