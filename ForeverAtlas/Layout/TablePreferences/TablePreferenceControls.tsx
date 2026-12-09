// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Checkbox } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { Message } from '@cratis/components/Display';
import { tablePreferencesText } from './tablePreferencesText';
import './TablePreferences.css';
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

    return <div className='table-preferences'>
        <div className='table-preferences__row'>
            <Button size='small' variant='outline' aria-expanded={open} aria-controls={id} onClick={() => setOpen(!open)} label={text.title} />
            <Button size='small' variant='ghost' onClick={table.reset} label={text.reset} />
        </div>
        {table.fromSavedView && <p className='table-preferences__note'>{text.savedView}</p>}
        {table.failed && <Message severity='error' text={text.failed} />}
        <div id={id} hidden={!open}>
            {open && <div className='table-preferences__panel'>
                <fieldset className='table-preferences__columns'>
                    <legend>{text.columns}</legend>
                    <div className='table-preferences__row'>
                        {definition.columnIds.filter(key => !definition.required.includes(key)).map(key => (
                            <Checkbox key={key} label={label(key)} aria-label={label(key)} checked={isVisible(key)} onChange={checked => toggleColumn(key, checked)} />
                        ))}
                    </div>
                </fieldset>
                <div className='table-preferences__selects'>
                    <div>
                        <label htmlFor={`${id}-sort`}>{text.sort}</label>
                        <Dropdown id={`${id}-sort`} value={preferences.sortBy || originalOrder} options={sortOptions} optionLabel='label' optionValue='value'
                            onChange={sortBy => { if (typeof sortBy === 'string') change({ ...preferences, sortBy: sortBy === originalOrder ? '' : sortBy }); }} />
                    </div>
                    {preferences.sortBy && <div>
                        <label htmlFor={`${id}-direction`}>{text.direction}</label>
                        <Dropdown id={`${id}-direction`} value={preferences.direction} options={directions} optionLabel='label' optionValue='value'
                            onChange={direction => { if (direction === 'asc' || direction === 'desc') change({ ...preferences, direction }); }} />
                    </div>}
                    <div>
                        <label htmlFor={`${id}-rows`}>{text.rowLimit}</label>
                        <Dropdown id={`${id}-rows`} value={preferences.rowLimit} options={limits} optionLabel='label' optionValue='value'
                            onChange={rowLimit => { if (typeof rowLimit === 'number') change({ ...preferences, rowLimit }); }} />
                    </div>
                </div>
            </div>}
        </div>
    </div>;
};
