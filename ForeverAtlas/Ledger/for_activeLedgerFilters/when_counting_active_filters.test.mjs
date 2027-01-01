// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { activeLedgerFilters } from '../activeLedgerFilters.ts';

for (const [ruleset, character, count] of [
    [undefined, '', 0],
    ['classic', '', 1],
    [undefined, 'character', 1],
    ['classic', 'character', 2],
]) {
    test(`counts ${count} active filters for ${ruleset || 'all rulesets'} and ${character || 'all characters'}`, () => {
        assert.equal(activeLedgerFilters(ruleset, character), count);
    });
}
