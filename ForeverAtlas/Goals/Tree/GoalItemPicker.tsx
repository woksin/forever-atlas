// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { ComboBox } from '@cratis/components/Common';
import { designText } from '../../Design/designText';
import type { GoalItems } from './useGoalItems';
import { goalTreeText } from './goalTreeText';

interface GoalItemPickerProps {
    catalog: GoalItems;
    itemId: string;
    onPick: (itemId: string) => void;
}

const limit = 50;

/** Only retained catalog names are searchable. The goal still stores the selected ID, not the label. */
export const GoalItemPicker = ({ catalog, itemId, onPick }: GoalItemPickerProps) => {
    const { form: text } = useTranslation(goalTreeText);
    const { query } = useTranslation(designText);
    const id = useId();
    const [typed, setTyped] = useState('');
    const items = useMemo(() => [...catalog.names].map(([key, name]) => ({ key: String(key), name, label: `${name} (#${key})` })), [catalog.names]);
    const options = useMemo(() => {
        const needle = typed.trim().toLowerCase();
        return items.filter(item => !needle || item.name.toLowerCase().includes(needle)).slice(0, limit);
    }, [items, typed]);
    const { error } = catalog;
    // A chosen item stays an option even when the typed text filters it out, so the selection never vanishes.
    const chosen = items.find(item => item.key === itemId);
    const shown = chosen && !options.includes(chosen) ? [chosen, ...options] : options;
    return (
        <div className='goals-field'>
            <label htmlFor={id} className='goals-field__label'>{text.itemSearch}</label>
            <ComboBox id={id} filter='none' options={shown} value={chosen?.key ?? null} inputValue={typed}
                onInputChange={setTyped} onChange={key => onPick(key ?? '')}
                loading={catalog.loading} loadingMessage={query.loading} emptyMessage={text.noMatchingItems}
                invalid={!!error} errorMessage={error} />
        </div>
    );
};
