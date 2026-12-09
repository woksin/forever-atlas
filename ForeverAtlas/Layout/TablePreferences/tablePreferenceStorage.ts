// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { TableId } from './TableId';
import { TablePreferenceSnapshot } from './TablePreferenceSnapshot';
import { TablePreferences } from './TablePreferences';
import { tablePreferenceDefinitions } from './tablePreferenceDefinitions';

export const tablePreferenceKey = (workspaceId: string, tableId: TableId) => `forever-atlas.table-preferences.v1.${workspaceId}.${tableId}`;
const changeEvent = 'forever-atlas:table-preferences';

const asRecord = (value: unknown) => value && typeof value === 'object' && !Array.isArray(value)
    ? value as Record<string, unknown> : undefined;

const normalizeColumns = (tableId: TableId, values: unknown): readonly string[] => {
    const { columnIds, required, defaults } = tablePreferenceDefinitions[tableId];
    if (!Array.isArray(values) || !columnIds.some(id => values.includes(id))) return defaults.visibleColumns;
    return columnIds.filter(id => required.includes(id) || values.includes(id));
};

const normalizeSort = (tableId: TableId, sortBy: unknown, direction: unknown) => {
    const { sortKeys, defaults } = tablePreferenceDefinitions[tableId];
    const fallback = { sortBy: defaults.sortBy, direction: defaults.direction };
    if (typeof sortBy !== 'string' || (sortBy !== defaults.sortBy && !sortKeys.includes(sortBy))) return fallback;
    if (direction !== 'asc' && direction !== 'desc') return fallback;
    return { sortBy, direction } as const;
};

const normalize = (tableId: TableId, value: Record<string, unknown>): TablePreferences => {
    const { rowLimits, defaults } = tablePreferenceDefinitions[tableId];
    const { visibleColumns, sortBy, direction, rowLimit } = value;
    return {
        visibleColumns: normalizeColumns(tableId, visibleColumns),
        ...normalizeSort(tableId, sortBy, direction),
        rowLimit: typeof rowLimit === 'number' && rowLimits.includes(rowLimit) ? rowLimit : defaults.rowLimit,
    };
};

export const tablePreferenceSnapshot = (tableId: TableId, preferences: TablePreferences): TablePreferenceSnapshot => ({
    version: 1, tableId, preferences: normalize(tableId, { ...preferences }),
});

export const decodeTablePreferenceSnapshot = (tableId: TableId, value: unknown): TablePreferenceSnapshot | undefined => {
    const record = asRecord(value);
    if (record?.version !== 1 || record.tableId !== tableId) return undefined;
    const preferences = asRecord(record.preferences);
    return preferences && { version: 1, tableId, preferences: normalize(tableId, preferences) };
};

export const readTablePreferenceValue = (key: string): string | null => {
    try { return localStorage.getItem(key); } catch { return null; }
};

export const decodeTablePreferenceValue = (tableId: TableId, raw: string | null): TablePreferences => {
    try {
        const snapshot = raw && decodeTablePreferenceSnapshot(tableId, JSON.parse(raw));
        if (snapshot) return snapshot.preferences;
    } catch { /* Invalid JSON is treated as unset. */ }
    return tablePreferenceDefinitions[tableId].defaults;
};

export const storeTablePreferences = (key: string, snapshot?: TablePreferenceSnapshot): boolean => {
    try {
        if (snapshot) localStorage.setItem(key, JSON.stringify(snapshot));
        else localStorage.removeItem(key);
    } catch {
        return false;
    }
    window.dispatchEvent(new CustomEvent(changeEvent, { detail: key }));
    return true;
};

export const subscribeToTablePreferences = (key: string, notify: () => void) => {
    const onStorage = (event: StorageEvent) => { if (event.key === key || event.key === null) notify(); };
    const onChange = (event: Event) => { if (event instanceof CustomEvent && event.detail === key) notify(); };
    window.addEventListener('storage', onStorage);
    window.addEventListener(changeEvent, onChange);
    return () => {
        window.removeEventListener('storage', onStorage);
        window.removeEventListener(changeEvent, onChange);
    };
};
