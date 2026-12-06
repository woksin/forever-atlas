// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useMemo, useState, useSyncExternalStore } from 'react';
import { useSearchParams } from 'react-router-dom';
import { useSavedViews } from '../SavedViews/SavedViewsProvider';
import { tableViewParam } from '../SavedViews/tableForSavedView';
import { TableId } from './TableId';
import { TablePreferences } from './TablePreferences';
import { tablePreferenceDefinitions } from './tablePreferenceDefinitions';
import { decodeTablePreferenceValue, readTablePreferenceValue, storeTablePreferences, subscribeToTablePreferences, tablePreferenceKey, tablePreferenceSnapshot } from './tablePreferenceStorage';

export const useTablePreferences = (workspaceId: string, tableId: TableId) => {
    const { workspaceId: viewWorkspace, activeTableView } = useSavedViews();
    const [, setParams] = useSearchParams();
    const definition = tablePreferenceDefinitions[tableId];
    const key = tablePreferenceKey(workspaceId, tableId);
    const subscribe = useCallback((notify: () => void) => subscribeToTablePreferences(key, notify), [key]);
    const read = useCallback(() => readTablePreferenceValue(key), [key]);
    const raw = useSyncExternalStore(subscribe, read, () => null);
    const local = useMemo(() => decodeTablePreferenceValue(tableId, raw), [tableId, raw]);
    const saved = viewWorkspace === workspaceId && activeTableView?.tablePreferences?.tableId === tableId ? activeTableView : undefined;
    const preferences = saved?.tablePreferences?.preferences ?? local;
    const [resetRevision, setResetRevision] = useState(0);
    const scope = `${key}:${saved?.id ?? ''}`;
    const [failedScope, setFailedScope] = useState<string>();

    const change = (next?: TablePreferences) => {
        const ok = storeTablePreferences(key, next && tablePreferenceSnapshot(tableId, next));
        setFailedScope(ok ? undefined : scope);
        if (ok && !next) setResetRevision(current => current + 1);
        if (ok && saved) setParams(previous => {
            const params = new URLSearchParams(previous);
            params.delete(tableViewParam);
            return params;
        }, { replace: true });
    };
    return {
        definition, preferences, scope: `${scope}:${resetRevision}`, change,
        failed: failedScope === scope,
        fromSavedView: !!saved,
        isVisible: (id: string) => preferences.visibleColumns.includes(id),
        reset: () => change(),
    };
};
