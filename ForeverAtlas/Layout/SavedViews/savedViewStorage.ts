// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { decodeTablePreferenceSnapshot } from '../TablePreferences/tablePreferenceStorage';
import { SavedView } from './SavedView';
import { SavedViewPath } from './SavedViewPath';
import { tableForSavedView } from './tableForSavedView';

export const maxSavedViewNameLength = 120;
export const validSavedViewName = (value: unknown): value is string =>
    typeof value === 'string' && value.trim().length > 0 && value.length <= maxSavedViewNameLength;
export const savedViewStorageKey = (workspaceId: string) => `forever-atlas.saved-views.v1.${workspaceId}`;

const isSavedView = (value: unknown): value is Pick<SavedView, 'id' | 'name' | 'path' | 'query'> & { tablePreferences?: unknown } => {
    if (value === null || typeof value !== 'object') return false;
    const { id, name, path, query } = value as Record<string, unknown>;
    return typeof id === 'string' && id.length > 0 && validSavedViewName(name) &&
        Object.values(SavedViewPath).some(allowed => allowed === path) && typeof query === 'string';
};

export const decodeSavedViews = (raw: string | null): SavedView[] => {
    try {
        const parsed: unknown = JSON.parse(raw ?? '[]');
        const ids = new Set<string>();
        return Array.isArray(parsed) ? parsed.flatMap((entry: unknown): SavedView[] => {
            if (!isSavedView(entry) || ids.has(entry.id)) return [];
            ids.add(entry.id);
            const { id, name, path, query, tablePreferences: stored } = entry;
            const tableId = tableForSavedView(path, new URLSearchParams(query));
            const tablePreferences = tableId && decodeTablePreferenceSnapshot(tableId, stored);
            return [{ id, name, path, query, ...(tablePreferences && { tablePreferences }) }];
        }) : [];
    } catch {
        return [];
    }
};

export const readSavedViews = (key: string) => {
    try {
        return readState(key).views;
    } catch {
        return [];
    }
};

export const writeSavedViews = (key: string, change: (views: SavedView[]) => SavedView[] | undefined): SavedView[] | undefined => {
    try {
        const state = readState(key);
        const next = change(state.views);
        if (!next) return undefined;
        if (JSON.stringify(next) === JSON.stringify(state.views)) return state.views;
        const history = [...state.history.filter(inWindow), { at: Date.now(), before: state.views }].slice(-25);
        localStorage.setItem(key, JSON.stringify({ views: next, history }));
        return next;
    } catch {
        return undefined;
    }
};

// v1 arrays still load; the first edit adds a bounded undo stack in the same atomic storage value.
interface SavedViewEdit {
    at: number;
    before: SavedView[];
}

const readState = (key: string): { views: SavedView[]; history: SavedViewEdit[] } => {
    const raw = localStorage.getItem(key);
    let value: unknown;
    try { value = JSON.parse(raw ?? '[]'); } catch { return { views: [], history: [] }; }
    if (Array.isArray(value) || !value || typeof value !== 'object' || !('views' in value))
        return { views: decodeSavedViews(raw), history: [] };
    const history = 'history' in value && Array.isArray(value.history) ? value.history.flatMap((entry: unknown) => {
        if (!entry || typeof entry !== 'object' || !('at' in entry) || typeof entry.at !== 'number' || !('before' in entry) || !Array.isArray(entry.before)) return [];
        return [{ at: entry.at, before: decodeSavedViews(JSON.stringify(entry.before)) }];
    }) : [];
    return { views: decodeSavedViews(JSON.stringify(value.views)), history };
};

const inWindow = (entry: SavedViewEdit) => Date.now() - entry.at <= 7 * 24 * 60 * 60 * 1000;

export const canUndoSavedViews = (key: string): boolean => {
    try { return readState(key).history.some(inWindow); } catch { return false; }
};

export const undoSavedViewChange = (key: string, expected: SavedView[]): SavedView[] | undefined => {
    try {
        const state = readState(key);
        if (JSON.stringify(state.views) !== JSON.stringify(expected)) return undefined;
        const history = state.history.filter(inWindow);
        const entry = history.pop();
        if (!entry) return undefined;
        localStorage.setItem(key, JSON.stringify({ views: entry.before, history }));
        return entry.before;
    } catch {
        return undefined;
    }
};
