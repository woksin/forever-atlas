// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { consumableGroupChangeText } from './consumableGroupChangeText.ts';

/** How Recent changes words the consumable group changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'consumable-group-saved': locale => consumableGroupChangeText.forLocale(locale ?? 'en').changes.saved,
    'consumable-group-removed': locale => consumableGroupChangeText.forLocale(locale ?? 'en').changes.removed,
};
