// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { rosterPlanChangeText } from './rosterPlanChangeText.ts';

/** How Recent changes words the roster plan changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'roster-plan-set': locale => rosterPlanChangeText.forLocale(locale ?? 'en').changes.set,
    'roster-plan-cleared': locale => rosterPlanChangeText.forLocale(locale ?? 'en').changes.cleared,
};
