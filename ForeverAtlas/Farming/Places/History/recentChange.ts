// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { placeNoteChangeText } from './placeNoteChangeText.ts';

/** How Recent changes words the place note changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'place-note-added': locale => placeNoteChangeText.forLocale(locale ?? 'en').changes.added,
    'place-note-edited': locale => placeNoteChangeText.forLocale(locale ?? 'en').changes.edited,
    'place-note-removed': locale => placeNoteChangeText.forLocale(locale ?? 'en').changes.removed,
    'place-note-restored': locale => placeNoteChangeText.forLocale(locale ?? 'en').changes.restored,
};
