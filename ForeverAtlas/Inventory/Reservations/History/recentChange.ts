// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { itemReserveChangeText } from './itemReserveChangeText.ts';

/** How Recent changes words the reserve changes this slice's own history contributes; the key matches the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'item-reserve-set': locale => itemReserveChangeText.forLocale(locale ?? 'en').changes.set,
};
