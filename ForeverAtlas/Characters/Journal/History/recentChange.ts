// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { journalNoteChangeText } from './journalNoteChangeText.ts';

/** How Recent changes words the journal note changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'journal-note-added': locale => journalNoteChangeText.forLocale(locale ?? 'en').changes.added,
    'journal-note-edited': locale => journalNoteChangeText.forLocale(locale ?? 'en').changes.edited,
    'journal-note-deleted': locale => journalNoteChangeText.forLocale(locale ?? 'en').changes.deleted,
    'journal-note-pin-changed': locale => journalNoteChangeText.forLocale(locale ?? 'en').changes.pinChanged,
    'journal-note-restored': locale => journalNoteChangeText.forLocale(locale ?? 'en').changes.restored,
};
