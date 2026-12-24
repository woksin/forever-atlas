// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Dropdown } from '@cratis/components/Dropdown';
import { inventoryText } from '../inventoryText';
import { type HoldingLocation, holdingLocations } from './inventorySections';

/** Which location the holdings table shows. */
export const LocationFilter = ({ value, onChange }: { value: HoldingLocation; onChange: (location: HoldingLocation) => void }) => {
    const { view, tabs } = useTranslation(inventoryText);
    const id = useId();
    return (
        <div className='inventory-field inventory-field--select'>
            <label className='inventory-field__label' id={`${id}-label`} htmlFor={id}>{view.locationLabel}</label>
            <Dropdown<string | null> id={id} aria-labelledby={`${id}-label`} placeholder=''
                value={value} onChange={next => { const location = holdingLocations.find(candidate => candidate === next); if (location) onChange(location); }}
                options={holdingLocations.map(location => ({ value: location, label: tabs[location] }))} />
        </div>
    );
};
