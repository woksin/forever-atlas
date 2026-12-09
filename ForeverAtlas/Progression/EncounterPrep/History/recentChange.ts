// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';
import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';

const encounterPrepChangeText = defineTranslations('en', {
    saved: 'Encounter prep note saved: {label}',
    removed: 'Encounter prep note removed: {label}',
}, {
    nb: {
        saved: 'Forberedelsesnotat lagret: {label}',
        removed: 'Forberedelsesnotat fjernet: {label}',
    },
});

/** How Recent changes words the encounter prep note changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'encounter-prep-note-saved': locale => encounterPrepChangeText.forLocale(locale ?? 'en').saved,
    'encounter-prep-note-removed': locale => encounterPrepChangeText.forLocale(locale ?? 'en').removed,
};
