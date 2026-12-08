// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { farmSessionChangeText } from './farmSessionChangeText.ts';

/** How Recent changes words the farm session changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'farm-session-note-added': locale => farmSessionChangeText.forLocale(locale ?? 'en').changes.noteAdded,
    'farm-session-note-removed': locale => farmSessionChangeText.forLocale(locale ?? 'en').changes.noteRemoved,
    'farm-session-route-changed': locale => farmSessionChangeText.forLocale(locale ?? 'en').changes.routeChanged,
};
