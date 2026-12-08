// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { levelingTargetText } from './levelingTargetText.ts';

/** How Recent changes words the leveling target changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'leveling-target-set': locale => levelingTargetText.forLocale(locale ?? 'en').changes.set,
    'leveling-target-cleared': locale => levelingTargetText.forLocale(locale ?? 'en').changes.cleared,
};
