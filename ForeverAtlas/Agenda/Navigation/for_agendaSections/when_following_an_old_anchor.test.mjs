// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { test } from 'node:test';
import { movedAnchorPath } from '../agendaSections.ts';

for (const [hash, path] of [
    ['#event-prep', '/agenda/events'],
    ['#pvp-weekly', '/agenda/events'],
    ['#realm-clock', '/agenda/lockouts'],
    ['', undefined],
    ['#agenda-list-title', undefined],
]) {
    test(`/agenda${hash} opens ${path ?? 'the list'}`, () => assert.equal(movedAnchorPath(hash), path));
}
