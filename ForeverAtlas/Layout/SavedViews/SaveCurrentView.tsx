// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Checkbox } from '@cratis/components/Common';
import { Box, Button } from '@mui/material';
import { useLocation } from 'react-router-dom';
import { decodeTablePreferenceValue, readTablePreferenceValue, tablePreferenceKey, tablePreferenceSnapshot } from '../TablePreferences/tablePreferenceStorage';
import { SavedViewNameForm } from './SavedViewNameForm';
import { SavedViewPath, savedViewPath } from './SavedViewPath';
import { useSavedViews } from './SavedViewsProvider';
import { savedViewsText } from './savedViewsText';
import { tableForSavedView } from './tableForSavedView';

const SaveViewEditor = ({ onSave, offersTable }: { onSave: (name: string, includeTable: boolean) => boolean; offersTable: boolean }) => {
    const text = useTranslation(savedViewsText);
    const [open, setOpen] = useState(false);
    const [includeTable, setIncludeTable] = useState(true);
    const trigger = useRef<HTMLButtonElement>(null);
    const close = () => {
        setOpen(false);
        trigger.current?.focus();
    };
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', alignItems: 'flex-end', gap: 1, mb: 1 }}>
            <Button ref={trigger} size='small' variant='outlined' aria-expanded={open} onClick={open ? close : () => { setIncludeTable(true); setOpen(true); }}>{text.saveCurrent}</Button>
            {open && <SavedViewNameForm onSave={name => onSave(name, offersTable && includeTable)} onClose={close}>
                {offersTable && <Checkbox label={text.includeTable} aria-label={text.includeTable} checked={includeTable} onChange={setIncludeTable} />}
            </SavedViewNameForm>}
        </Box>
    );
};

export const SaveCurrentView = ({ marketKey }: { marketKey?: string } = {}) => {
    const { workspaceId, create, activeTableView } = useSavedViews();
    const { pathname, search, key } = useLocation();
    const path = savedViewPath(pathname);
    if (!path || !workspaceId || (path === SavedViewPath.Market && !marketKey)) return null;
    const params = new URLSearchParams(search);
    if (marketKey) params.set('market', marketKey);
    const tableId = tableForSavedView(path, params);
    const save = (name: string, includeTable: boolean) => {
        if (!tableId || !includeTable) return create(name, path, params.toString());
        const active = activeTableView?.tablePreferences;
        const raw = readTablePreferenceValue(tablePreferenceKey(workspaceId, tableId));
        const snapshot = active?.tableId === tableId ? active : tablePreferenceSnapshot(tableId, decodeTablePreferenceValue(tableId, raw));
        return create(name, path, params.toString(), snapshot);
    };

    return <SaveViewEditor key={`${workspaceId}:${key}`} offersTable={!!tableId} onSave={save} />;
};
