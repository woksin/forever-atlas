// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { trackedWeaponTypeChangeText } from './trackedWeaponTypeChangeText.ts';

/** How Recent changes words the tracked weapon type changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'tracked-weapon-type-changed': locale => trackedWeaponTypeChangeText.forLocale(locale ?? 'en').changes.changed,
};
