// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { inventoryText } from '../../Inventory/inventoryText';
import { progressionText } from '../../Progression/progressionText';
import { todayText } from '../../Today/todayText';
import { SavedViewPath } from './SavedViewPath';

const today = todayText.forLocale('en');
const oneOf = (values: readonly string[]) => (value: string) => values.includes(value);
const character = (value: string) => value.trim() !== '';
const market = (value: string) => /^[^/\s]+\/[^/\s]+\/[^/\s]+$/.test(value);
const rules: Record<SavedViewPath, Record<string, (value: string) => boolean>> = {
    [SavedViewPath.Today]: {
        character: value => character(value) && value !== 'all',
        kind: oneOf(Object.keys(today.kind)),
        eligibility: oneOf(Object.keys(today.eligibility)),
        frontier: value => value === '1',
        market,
    },
    [SavedViewPath.Agenda]: { character },
    [SavedViewPath.Inventory]: { character, tab: oneOf(Object.keys(inventoryText.forLocale('en').tabs)) },
    [SavedViewPath.Ledger]: { character },
    [SavedViewPath.Market]: { market },
    [SavedViewPath.Progression]: { character, tab: oneOf(Object.keys(progressionText.forLocale('en').page.tabs)) },
};

/** Match the pages' single-value URL filters. Workspace and transient UI state are not filters. */
export const savedViewFilters = (path: SavedViewPath, query: string) => {
    const source = new URLSearchParams(query);
    const filters = new URLSearchParams();
    for (const [key, isValid] of Object.entries(rules[path])) {
        const value = source.get(key);
        if (value !== null && isValid(value)) filters.set(key, value);
    }
    return filters;
};
