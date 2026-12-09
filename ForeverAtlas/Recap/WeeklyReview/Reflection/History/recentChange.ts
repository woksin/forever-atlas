// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { weeklyReflectionChangeText } from './weeklyReflectionChangeText.ts';

/** How Recent changes words the weekly reflection changes this slice's own history contributes; the key matches the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'weekly-reflection-changed': locale => weeklyReflectionChangeText.forLocale(locale ?? 'en').changes.changed,
};
