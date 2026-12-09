// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { changesText } from '../../../Workspaces/Changes/changesText.ts';
import { recentChangeDescriptions } from '../recentChange.ts';

// The key of each change and the legacy kind whose wording it must keep.
const kinds = {
    'goal-defined': 'goalDefined',
    'goal-renamed': 'goalRenamed',
    'goal-edited': 'goalEdited',
    'goal-deadline-changed': 'goalDeadlineChanged',
    'goal-linked': 'goalLinked',
    'goal-marked-done': 'goalMarkedDone',
    'goal-mark-cleared': 'goalMarkCleared',
    'goal-archived': 'goalArchived',
    'goal-restored': 'goalRestored',
    'gold-goal-changed': 'goldGoalChanged',
    'collection-goal-changed': 'collectionGoalChanged',
};

for (const [key, kind] of Object.entries(kinds)) {
    for (const locale of ['en', 'nb', undefined]) {
        test(`${key} keeps the wording of ${kind} for ${locale}`, () => {
            assert.equal(recentChangeDescriptions[key](locale), changesText.forLocale(locale ?? 'en').kinds[kind]);
        });
    }
}
