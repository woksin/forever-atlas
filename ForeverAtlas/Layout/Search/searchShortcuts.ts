// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { SearchEntity } from './SearchEntity';
import { searchEntityDestination } from './searchEntityDestination';
import { maximumTermLength, searchInput } from './searchInput';

interface SearchShortcuts {
    searches: string[];
    opened: SearchEntity[];
    pins: SearchEntity[];
}

export const shortcutLimit = 8;
const maximumQueryLength = maximumTermLength + 'character: '.length;
const maximumLabelLength = 120;
const maximumKeyLength = 250;
const empty = (): SearchShortcuts => ({ searches: [], opened: [], pins: [] });
const keyFor = (workspaceId: string) => `forever-atlas.search-shortcuts.v1.${workspaceId}`;

export const searchEntity = (key: string, label: string, isSample = false): SearchEntity | undefined =>
    key.length <= maximumKeyLength && label.trim() && searchEntityDestination(key)
        ? { key, label: label.trim().slice(0, maximumLabelLength), isSample } : undefined;

const readEntities = (entries: unknown): SearchEntity[] => {
    if (!Array.isArray(entries)) return [];
    const keys = new Set<string>();
    return entries.slice(0, shortcutLimit).flatMap((entry: unknown) => {
        if (!entry || typeof entry !== 'object' || !('key' in entry) || !('label' in entry) ||
            typeof entry.key !== 'string' || typeof entry.label !== 'string' || keys.has(entry.key)) return [];
        const entity = searchEntity(entry.key, entry.label, 'isSample' in entry && entry.isSample === true);
        if (!entity) return [];
        keys.add(entity.key);
        return [entity];
    });
};

export const readSearchShortcuts = (workspaceId?: string): SearchShortcuts => {
    if (!workspaceId) return empty();
    try {
        const raw = localStorage.getItem(keyFor(workspaceId));
        if (!raw || raw.length > 24000) return empty();
        const value: unknown = JSON.parse(raw);
        if (!value || typeof value !== 'object') return empty();
        const searches = 'searches' in value && Array.isArray(value.searches) ? value.searches.slice(0, shortcutLimit)
            .filter((entry: unknown): entry is string => typeof entry === 'string' && !!entry.trim() && entry.length <= maximumQueryLength) : [];
        return {
            searches,
            opened: readEntities('opened' in value ? value.opened : undefined),
            pins: readEntities('pins' in value ? value.pins : undefined),
        };
    } catch {
        return empty();
    }
};

export const writeSearchShortcuts = (workspaceId: string, change: (state: SearchShortcuts) => SearchShortcuts): SearchShortcuts => {
    const next = change(readSearchShortcuts(workspaceId));
    if (!next.searches.length && !next.opened.length && !next.pins.length) localStorage.removeItem(keyFor(workspaceId));
    else localStorage.setItem(keyFor(workspaceId), JSON.stringify(next));
    return next;
};

export const rememberSearch = (state: SearchShortcuts, search: string): SearchShortcuts => {
    const { scope, term } = searchInput(search.toLowerCase());
    const otherSearches = state.searches.filter(value => {
        const other = searchInput(value.toLowerCase());
        return other.scope !== scope || other.term !== term;
    });
    return { ...state, searches: [search, ...otherSearches].slice(0, shortcutLimit) };
};

export const rememberEntity = (entities: SearchEntity[], entity: SearchEntity) =>
    [entity, ...entities.filter(value => value.key !== entity.key)].slice(0, shortcutLimit);
