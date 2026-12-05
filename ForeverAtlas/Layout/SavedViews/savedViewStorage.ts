// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { SavedView } from './SavedView';
import { SavedViewPath } from './SavedViewPath';

export const maxSavedViewNameLength = 120;
export const validSavedViewName = (value: unknown): value is string =>
    typeof value === 'string' && value.trim().length > 0 && value.length <= maxSavedViewNameLength;
export const savedViewStorageKey = (workspaceId: string) => `forever-atlas.saved-views.v1.${workspaceId}`;

const isSavedView = (value: unknown): value is SavedView => {
    if (value === null || typeof value !== 'object') return false;
    const { id, name, path, query } = value as Record<string, unknown>;
    return typeof id === 'string' && id.length > 0 && validSavedViewName(name) &&
        Object.values(SavedViewPath).some(allowed => allowed === path) && typeof query === 'string';
};

export const decodeSavedViews = (raw: string | null): SavedView[] => {
    try {
        const parsed: unknown = JSON.parse(raw ?? '[]');
        const ids = new Set<string>();
        return Array.isArray(parsed) ? parsed.filter((entry: unknown): entry is SavedView => {
            if (!isSavedView(entry) || ids.has(entry.id)) return false;
            ids.add(entry.id);
            return true;
        }) : [];
    } catch {
        return [];
    }
};

export const readSavedViews = (key: string) => {
    try {
        return decodeSavedViews(localStorage.getItem(key));
    } catch {
        return [];
    }
};

export const writeSavedViews = (key: string, change: (views: SavedView[]) => SavedView[]): SavedView[] | undefined => {
    try {
        const next = change(decodeSavedViews(localStorage.getItem(key)));
        localStorage.setItem(key, JSON.stringify(next));
        return next;
    } catch {
        return undefined;
    }
};
