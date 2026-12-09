// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { pvpBonusWeekNoteChangeText } from './pvpBonusWeekNoteChangeText.ts';

/** How Recent changes words the bonus-week note changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'pvp-bonus-week-note-set': locale => pvpBonusWeekNoteChangeText.forLocale(locale ?? 'en').changes.set,
    'pvp-bonus-week-note-cleared': locale => pvpBonusWeekNoteChangeText.forLocale(locale ?? 'en').changes.cleared,
};
