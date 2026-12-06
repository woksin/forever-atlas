// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Checkbox } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { Alert, Box, Button, Typography } from '@mui/material';
import { tablePreferencesText } from './tablePreferencesText';
import type { useTablePreferences } from './useTablePreferences';

const originalOrder = 'original-order';

interface TablePreferenceControlsProps {
    table: ReturnType<typeof useTablePreferences>;
    headings: readonly string[];
}

export const TablePreferenceControls = ({ table, headings }: TablePreferenceControlsProps) => {
    const text = useTranslation(tablePreferencesText);
    const [open, setOpen] = useState(false);
    const id = useId();
    const { definition, preferences, change, isVisible } = table;
    const label = (columnId: string) => headings[definition.columnIds.indexOf(columnId)];
    const sortOptions = definition.sortKeys.map(value => ({ value, label: label(value) }));
    if (!definition.defaults.sortBy) sortOptions.unshift({ value: originalOrder, label: text.defaultOrder });
    const directions = [{ value: 'asc', label: text.ascending }, { value: 'desc', label: text.descending }];
    const limits = definition.rowLimits.map(value => ({ value, label: String(value) }));
    const toggleColumn = (columnId: string, checked: boolean) => change({ ...preferences, visibleColumns: checked
        ? [...preferences.visibleColumns, columnId] : preferences.visibleColumns.filter(id => id !== columnId) });

    return <Box sx={{ display: 'grid', justifyItems: 'start', gap: 1 }}>
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>
            <Button size='small' variant='outlined' aria-expanded={open} aria-controls={id} onClick={() => setOpen(!open)}>{text.title}</Button>
            <Button size='small' onClick={table.reset}>{text.reset}</Button>
        </Box>
        {table.fromSavedView && <Typography variant='body2' color='text.secondary'>{text.savedView}</Typography>}
        {table.failed && <Alert severity='error'>{text.failed}</Alert>}
        <Box id={id} hidden={!open}>
            {open && <Box sx={{ display: 'grid', gap: 1 }}>
                <Box component='fieldset' sx={{ m: 0, minWidth: 0 }}>
                    <legend>{text.columns}</legend>
                    <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>
                        {definition.columnIds.filter(key => !definition.required.includes(key)).map(key => (
                            <Checkbox key={key} label={label(key)} aria-label={label(key)} checked={isVisible(key)} onChange={checked => toggleColumn(key, checked)} />
                        ))}
                    </Box>
                </Box>
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 2 }}>
                    <Box>
                        <Typography component='label' htmlFor={`${id}-sort`}>{text.sort}</Typography>
                        <Dropdown id={`${id}-sort`} value={preferences.sortBy || originalOrder} options={sortOptions} optionLabel='label' optionValue='value'
                            onChange={sortBy => { if (typeof sortBy === 'string') change({ ...preferences, sortBy: sortBy === originalOrder ? '' : sortBy }); }} />
                    </Box>
                    {preferences.sortBy && <Box>
                        <Typography component='label' htmlFor={`${id}-direction`}>{text.direction}</Typography>
                        <Dropdown id={`${id}-direction`} value={preferences.direction} options={directions} optionLabel='label' optionValue='value'
                            onChange={direction => { if (direction === 'asc' || direction === 'desc') change({ ...preferences, direction }); }} />
                    </Box>}
                    <Box>
                        <Typography component='label' htmlFor={`${id}-rows`}>{text.rowLimit}</Typography>
                        <Dropdown id={`${id}-rows`} value={preferences.rowLimit} options={limits} optionLabel='label' optionValue='value'
                            onChange={rowLimit => { if (typeof rowLimit === 'number') change({ ...preferences, rowLimit }); }} />
                    </Box>
                </Box>
            </Box>}
        </Box>
    </Box>;
};
