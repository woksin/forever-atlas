// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { restockProfileChangeText } from './restockProfileChangeText.ts';

/** How Recent changes words the restock profile changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'restock-profile-saved': locale => restockProfileChangeText.forLocale(locale ?? 'en').changes.saved,
    'restock-profile-put-back': locale => restockProfileChangeText.forLocale(locale ?? 'en').changes.putBack,
};
