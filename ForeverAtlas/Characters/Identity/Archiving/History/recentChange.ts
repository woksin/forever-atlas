// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { characterArchiveChangeText } from './characterArchiveChangeText.ts';

/** How Recent changes words the archivings and restorings this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'character-archived': locale => characterArchiveChangeText.forLocale(locale ?? 'en').changes.archived,
    'character-restored': locale => characterArchiveChangeText.forLocale(locale ?? 'en').changes.restored,
};
