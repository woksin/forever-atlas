// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { gdkpHistoryText } from './gdkpHistoryText.ts';

/** How Recent changes words the GDKP entry changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'gdkp-cash-recorded': locale => gdkpHistoryText.forLocale(locale ?? 'en').changes.recorded,
    'gdkp-cash-revised': locale => gdkpHistoryText.forLocale(locale ?? 'en').changes.revised,
    'gdkp-cash-voided': locale => gdkpHistoryText.forLocale(locale ?? 'en').changes.voided,
    'gdkp-cash-unvoided': locale => gdkpHistoryText.forLocale(locale ?? 'en').changes.unvoided,
};
