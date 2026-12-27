// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { attemptsForChance, huntersWhoSawIt } from '../hundredHunters.ts';

for (const [chance, wanted, attempts] of [[0.01, 0.5, 69], [0.01, 0.9, 230], [0.5, 0.75, 2], [0.5, 0.5, 1], [1, 0.9, 1], [1e-9, 0.5, undefined]]) {
    test(`a ${chance} chance reaches ${wanted} after ${attempts} attempts`, () => assert.equal(attemptsForChance(chance, wanted), attempts));
}

for (const [seen, hunters] of [[0, 0], [0.0001, 1], [0.634, 63], [0.9999, 99], [1, 100]]) {
    test(`${seen} is shown as ${hunters} of 100 hunters`, () => assert.equal(huntersWhoSawIt(seen), hunters));
}
