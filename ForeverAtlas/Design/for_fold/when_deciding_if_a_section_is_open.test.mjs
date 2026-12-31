// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { isSectionOpen, isUnsavedDraft } from '../fold.ts';

test('a section follows its data until the user opens or closes it', () => {
    assert.equal(isSectionOpen(undefined, false), false);
    assert.equal(isSectionOpen(undefined, true), true);
    assert.equal(isSectionOpen(false, true), false);
    assert.equal(isSectionOpen(true, false), true);
});

test('a draft is unsaved only when it matches neither the blank form nor a saved state', () => {
    const clean = [{ item: '' }, { item: '2589' }];
    assert.equal(isUnsavedDraft({ item: '' }, clean), false);
    assert.equal(isUnsavedDraft({ item: '2589' }, clean), false);
    assert.equal(isUnsavedDraft({ item: '25' }, clean), true);
});
