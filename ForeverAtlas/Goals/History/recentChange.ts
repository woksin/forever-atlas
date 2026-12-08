// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { goalChangeText } from './goalChangeText.ts';

const changes = (locale: string | undefined) => goalChangeText.forLocale(locale ?? 'en').changes;

/** How Recent changes words the goal changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'goal-defined': locale => changes(locale).defined,
    'goal-renamed': locale => changes(locale).renamed,
    'goal-edited': locale => changes(locale).edited,
    'goal-deadline-changed': locale => changes(locale).deadlineChanged,
    'goal-linked': locale => changes(locale).linked,
    'goal-marked-done': locale => changes(locale).markedDone,
    'goal-mark-cleared': locale => changes(locale).markCleared,
    'goal-archived': locale => changes(locale).archived,
    'goal-restored': locale => changes(locale).restored,
    'gold-goal-changed': locale => changes(locale).goldGoalChanged,
    'collection-goal-changed': locale => changes(locale).collectionGoalChanged,
};
