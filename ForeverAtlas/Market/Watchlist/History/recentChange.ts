// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { watchlistHistoryText } from './watchlistHistoryText.ts';

/** How Recent changes words the watchlist changes this slice's own histories contribute; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'watchlist-group-changed': locale => watchlistHistoryText.forLocale(locale ?? 'en').changes.groupChanged,
    'watchlist-item-organized': locale => watchlistHistoryText.forLocale(locale ?? 'en').changes.itemOrganized,
    'wanted-item-added': locale => watchlistHistoryText.forLocale(locale ?? 'en').changes.wantedItemAdded,
    'wanted-item-changed': locale => watchlistHistoryText.forLocale(locale ?? 'en').changes.wantedItemChanged,
    'wanted-item-removed': locale => watchlistHistoryText.forLocale(locale ?? 'en').changes.wantedItemRemoved,
};
