// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CharacterCaveatKind, QualityIssue } from './DataQualityContext';

/** Most severe first. */
const severity: readonly CharacterCaveatKind[] = ['unmapped', 'missingSection', 'staleSection', 'unknownIds'];

/** A row stays quiet: at most this many caveats are shown on it. */
export const maxRowCaveats = 2;

/** The distinct caveats the inbox raises for one character, most severe first and capped for a quiet row. */
export const characterCaveats = (issues: readonly QualityIssue[], characterId: string): CharacterCaveatKind[] => {
    const raised = new Set(issues.flatMap(({ subject }) => subject?.characterId === characterId ? [subject.caveat] : []));
    return severity.filter(kind => raised.has(kind)).slice(0, maxRowCaveats);
};
