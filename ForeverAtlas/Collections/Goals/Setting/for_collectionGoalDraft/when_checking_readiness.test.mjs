// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { isReadyDraft } from '../collectionGoalDraft.ts';

const filled = { kind: 0, collectibleId: 6, minutes: 30, sharedRun: null };

test('a goal can be followed without a shared run', () => {
    assert.equal(isReadyDraft(filled), true);
});

for (const [name, patch] of Object.entries({
    'no collectible': { collectibleId: null },
    'a fraction of an id': { collectibleId: 1.5 },
    'no minutes': { minutes: null },
    'more minutes than a block holds': { minutes: 481 },
    'a shared run of zero': { sharedRun: 0 },
})) {
    test(`a goal cannot be followed with ${name}`, () => {
        assert.equal(isReadyDraft({ ...filled, ...patch }), false);
    });
}
