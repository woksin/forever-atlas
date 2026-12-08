// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { characterLinkChangeText } from './characterLinkChangeText.ts';

/** How Recent changes words the links made and removed that this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'character-linked': locale => characterLinkChangeText.forLocale(locale ?? 'en').changes.linked,
    'character-unlinked': locale => characterLinkChangeText.forLocale(locale ?? 'en').changes.unlinked,
};
