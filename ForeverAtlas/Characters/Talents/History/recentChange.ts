// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { talentPlanChangeText } from './talentPlanChangeText.ts';

/** How Recent changes words the talent plan changes this slice's own history contributes; the key matches the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'talent-plan-changed': locale => talentPlanChangeText.forLocale(locale ?? 'en').changes.changed,
};
