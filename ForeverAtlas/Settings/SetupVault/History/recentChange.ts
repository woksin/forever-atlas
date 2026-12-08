// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { addonSetupChangeText } from './addonSetupChangeText.ts';

/** How Recent changes words the addon setup changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'addon-setup-saved': locale => addonSetupChangeText.forLocale(locale ?? 'en').changes.saved,
    'addon-setup-removed': locale => addonSetupChangeText.forLocale(locale ?? 'en').changes.removed,
};
