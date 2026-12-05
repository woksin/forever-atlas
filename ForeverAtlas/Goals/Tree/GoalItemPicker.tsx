// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Autocomplete, createFilterOptions, TextField } from '@mui/material';
import { designText } from '../../Design/designText';
import type { GoalItems } from './useGoalItems';
import { goalTreeText } from './goalTreeText';

interface GoalItemPickerProps {
    catalog: GoalItems;
    itemId: string;
    onPick: (itemId: string) => void;
}

const filterByName = createFilterOptions<{ itemId: number; name: string }>({ stringify: option => option.name, limit: 50, trim: true });

/** Only retained catalog names are searchable. The goal still stores the selected ID, not the label. */
export const GoalItemPicker = ({ catalog, itemId, onPick }: GoalItemPickerProps) => {
    const { form: text } = useTranslation(goalTreeText);
    const { query } = useTranslation(designText);
    const options = useMemo(() => [...catalog.names].map(([id, name]) => ({ itemId: id, name })), [catalog.names]);
    const { error } = catalog;
    return (
        <Autocomplete
            size='small'
            options={options}
            value={options.find(item => String(item.itemId) === itemId) ?? null}
            onChange={(_, item) => onPick(item ? String(item.itemId) : '')}
            getOptionKey={item => item.itemId}
            getOptionLabel={item => `${item.name} (#${item.itemId})`}
            filterOptions={filterByName}
            loading={catalog.loading}
            loadingText={query.loading}
            noOptionsText={text.noMatchingItems}
            sx={{ minWidth: 240 }}
            renderInput={params => <TextField {...params} label={text.itemSearch} error={!!error} helperText={error} />}
        />
    );
};
