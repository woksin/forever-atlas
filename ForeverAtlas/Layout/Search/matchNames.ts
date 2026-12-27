// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { searchWords } from './searchWords.ts';

/** Shorter terms match names only, so that two letters do not list every page. */
const minimumWordLength = 3;

interface Named {
    label: string;
}

/**
 * The entries whose name contains the term, then those found by one of their other words. An other word matches from
 * its start. The term is lower case; an empty term finds everything.
 */
export const matchNames = <T extends Named>(term: string, entries: readonly T[], keyOf: (entry: T) => string): T[] => {
    const byName = entries.filter(entry => entry.label.toLowerCase().includes(term));
    if (term.length < minimumWordLength) return byName;
    const byWord = entries.filter(entry => !byName.includes(entry) && searchWords[keyOf(entry)]?.some(word => word.startsWith(term)));
    return [...byName, ...byWord];
};
