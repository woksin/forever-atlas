// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { SearchScope } from './SearchScope.ts';

/** Mirrors the bounds of SearchWorkspace; the server also enforces them. */
export const minimumTermLength = 2;
export const maximumTermLength = 64;

const prefixes = new Map<string, SearchScope>([
    ['item', SearchScope.Item], ['gjenstand', SearchScope.Item],
    ['char', SearchScope.Character], ['character', SearchScope.Character], ['karakter', SearchScope.Character],
    ['goal', SearchScope.Goal], ['mål', SearchScope.Goal],
    ['place', SearchScope.Place], ['sted', SearchScope.Place],
    ['encounter', SearchScope.Encounter], ['boss', SearchScope.Encounter],
    ['note', SearchScope.Note], ['notat', SearchScope.Note],
]);

export const searchInput = (value: string) => {
    const text = value.trim();
    const colon = text.indexOf(':');
    const prefix = colon > 0 ? text.slice(0, colon).trim().toLowerCase() : '';
    const scope = prefixes.get(prefix);
    const term = scope ? text.slice(colon + 1).trim() : text;
    const boundedTerm = term.slice(0, maximumTermLength).trimEnd();
    return { scope, term, boundedTerm, recent: scope ? `${prefix}: ${boundedTerm}` : boundedTerm };
};
