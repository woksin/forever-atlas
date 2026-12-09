// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { characterRolesChangeText } from './characterRolesChangeText.ts';

/** How Recent changes words the role changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'character-roles-set': locale => characterRolesChangeText.forLocale(locale ?? 'en').changes.set,
};
