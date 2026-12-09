// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescription, RecentChangeDescriptions } from '../../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { charactersText } from '../../../charactersText.ts';
import { sectionSourcePinChangeText } from './sectionSourcePinChangeText.ts';

const sections = ['gold', 'professions', 'bags', 'bank'] as const;

// A contributed row carries no section, so the key names it and the section's word is filled in here.
const worded = (change: 'pinned' | 'cleared', section: typeof sections[number]): RecentChangeDescription => locale =>
    sectionSourcePinChangeText.forLocale(locale ?? 'en').changes[change]
        .replace('{section}', charactersText.forLocale(locale ?? 'en').sources.sections[section]);

/** How Recent changes words the source pin changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = Object.fromEntries(sections.flatMap(section => [
    [`section-source-pin-set-${section}`, worded('pinned', section)],
    [`section-source-pin-cleared-${section}`, worded('cleared', section)],
]));
