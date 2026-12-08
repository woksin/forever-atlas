// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { farmRouteChangeText } from './farmRouteChangeText.ts';

/** How Recent changes words the farm route version changes this slice's own history contributes; the key matches the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'farm-route-version-changed': locale => farmRouteChangeText.forLocale(locale ?? 'en').changes.versionChanged,
};
