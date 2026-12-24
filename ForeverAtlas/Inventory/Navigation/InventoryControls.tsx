// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { TextInput } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import type { Guid } from '@cratis/fundamentals';
import { CharacterFilterSelect } from '../../Characters/Filter/CharacterFilterSelect';
import type { CharacterFilter } from '../../Characters/Filter/useCharacterFilter';
import { DemoChip, FixtureNotice } from '../../Design/Planning';
import type { CharacterNames } from '../../Farming/useCharacterNames';
import { AvailabilityPolicyEditor } from '../Availability/Policy/AvailabilityPolicyEditor';
import type { InventoryOverview } from '../Holdings/Search/Search';
import { inventoryText } from '../inventoryText';
import { type InventoryTab, isHoldingLocation } from './inventorySections';
import { LocationFilter } from './LocationFilter';

interface InventoryControlsProps {
    tab: InventoryTab;
    onTab: (tab: InventoryTab) => void;
    workspaceId: Guid;
    overview: Pick<InventoryOverview, 'isDemo' | 'catalogVersion'>;
    characters: CharacterNames;
    filter: CharacterFilter;
    search: string;
    onSearch: (value: string) => void;
    state: string;
    onState: (value: string) => void;
}

/** The controls above the views of observed holdings; each shows only where it changes what the view lists. */
export const InventoryControls = ({ tab, onTab, workspaceId, overview, characters, filter, search, onSearch, state, onState }: InventoryControlsProps) => {
    const { view: text } = useTranslation(inventoryText);
    const searchId = useId();
    const stateId = useId();
    const showsRows = isHoldingLocation(tab);
    const narrowsItems = tab === 'totals' || tab === 'restock';
    const showsCharacterFilter = showsRows || narrowsItems || tab === 'vendorRun' || tab === 'currencies' || tab === 'sources';
    return <>
        <div className='inventory-row'>
            {overview.isDemo && <DemoChip />}
            <p className='inventory-body inventory-secondary'>{text.observedNote}</p>
        </div>
        <FixtureNotice version={overview.catalogVersion} />
        {(showsRows || narrowsItems) && <div className='inventory-form-actions'>
            <div className='inventory-field inventory-field--grow'>
                <label className='inventory-field__label' htmlFor={searchId}>{text.searchLabel}</label>
                <TextInput id={searchId} value={search} onChange={onSearch} />
            </div>
            {isHoldingLocation(tab) && <>
                <LocationFilter value={tab} onChange={onTab} />
                <div className='inventory-field inventory-field--select'>
                    <label className='inventory-field__label' id={`${stateId}-label`} htmlFor={stateId}>{text.stateLabel}</label>
                    <Dropdown<string | null> id={stateId} aria-labelledby={`${stateId}-label`} placeholder=''
                        value={state} onChange={value => { if (value != null) onState(value); }}
                        options={[
                            { value: 'any', label: text.stateAny },
                            { value: 'known', label: text.stateKnown },
                            { value: 'stale', label: text.stateStale },
                        ]} />
                </div>
            </>}
        </div>}
        {showsCharacterFilter && <CharacterFilterSelect characters={characters} filter={filter} />}
        {tab !== 'vendorRun' && tab !== 'explore' && <AvailabilityPolicyEditor workspaceId={workspaceId} />}
    </>;
};
