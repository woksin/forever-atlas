// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { withViewModel } from '@cratis/arc.react.mvvm';
import { useState } from 'react';
import { Button, Switch } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { useSellLabels } from '../useSellLabels';
import { SetSellKeepItem } from '../Keeping/Keeping';
import { SetSellThresholds } from '../Thresholds/Thresholds';
import { AuctionAssumptionsEditor } from '../Assumptions/AuctionAssumptionsEditor';
import { SellMarketEvidence } from './SellMarketEvidence';
import { SellKeepListViewModel, SellThresholdEditorViewModel } from './SellSettingsViewModels';
import { SellPreferences, SellThreshold } from './Preferences';
import '../Selling.css';

const defaults = { maxAgeHours: 4, minimumConfidence: 'medium', includeFixture: false };

const ThresholdEditor = withViewModel<SellThresholdEditorViewModel, { workspaceId: Guid; current: SellThreshold }>(SellThresholdEditorViewModel, ({ viewModel, props: { workspaceId, current } }) => {
    const { text } = useSellLabels();
    const [hours, setHours] = useState(String(current.maxAgeHours));
    const [confidence, setConfidence] = useState(current.minimumConfidence);
    const [includeFixture, setIncludeFixture] = useState(current.includeFixture);
    const [command] = SetSellThresholds.use();
    const { errors, succeeded } = viewModel.command;
    const busy = viewModel.busy;
    const valid = Number.isInteger(Number(hours)) && Number(hours) >= 1 && Number(hours) <= 168;
    const save = () => viewModel.save(command, workspaceId, Number(hours), confidence, includeFixture, text.settings.thresholds.failure);
    return <div className='sell-section'>
        <h3 className='sell-heading'>{text.settings.thresholds.title}</h3>
        <div className='sell-form sell-form--row'>
            <LabeledTextInput label={text.settings.thresholds.maxAge} value={hours} invalid={!valid} onChange={setHours} inputMode='numeric' />
            <LabeledDropdown label={text.settings.thresholds.confidence} value={confidence} onChange={setConfidence} width='180px'
                options={(['low', 'medium', 'high'] as const).map(level => ({ value: level, label: text.settings.thresholds[level] }))} />
            <Switch checked={includeFixture} onChange={setIncludeFixture} label={text.settings.thresholds.includeFixture} />
            <Button variant='outline' disabled={busy || !valid} onClick={save}>{text.settings.thresholds.save}</Button>
        </div>
        {succeeded && <p role='status' className='sell-text'>{text.settings.thresholds.saved}</p>}
        {errors.map(error => <Message key={error} severity='error' text={error} />)}
    </div>;
});

const KeepList = withViewModel<SellKeepListViewModel, { workspaceId: Guid; itemIds: number[] }>(SellKeepListViewModel, ({ viewModel, props: { workspaceId, itemIds } }) => {
    const { text, format } = useSellLabels();
    const [itemId, setItemId] = useState('');
    const [command] = SetSellKeepItem.use();
    const { errors } = viewModel.command;
    const busy = viewModel.busy;
    const id = Number(itemId);
    const valid = Number.isInteger(id) && id > 0 && id <= 2147483647;
    const setKeep = async (item: number, keep: boolean) => {
        if (await viewModel.setKeep(command, workspaceId, item, keep, text.settings.keep.failure) && keep) setItemId('');
    };
    return <div className='sell-section'>
        <h3 className='sell-heading'>{text.settings.keep.title}</h3>
        <p className='sell-text'>{text.settings.keep.note}</p>
        <div className='sell-form sell-form--row'>
            <LabeledTextInput label={text.settings.keep.itemId} value={itemId} onChange={setItemId} inputMode='numeric' />
            <Button variant='outline' disabled={!valid || busy || itemIds.includes(id)} onClick={() => setKeep(id, true)}>{text.settings.keep.keepItem}</Button>
        </div>
        <div className='sell-form sell-form--row'>
            {itemIds.length === 0 && <p className='sell-text'>{text.settings.keep.empty}</p>}
            {itemIds.map(item => <span key={item} className='sell-row'>
                <Tag severity='secondary' value={format.fill(text.settings.keep.item, { id: item })} />
                <Button variant='outline' size='small' disabled={busy} onClick={() => setKeep(item, false)}
                    aria-label={format.fill(text.settings.keep.remove, { id: item })}>×</Button>
            </span>)}
        </div>
        {errors.map(error => <Message key={error} severity='error' text={error} />)}
    </div>;
});

export const SellSettings = ({ workspaceId, preferences, marketKeys }: {
    workspaceId: Guid; preferences?: SellPreferences; marketKeys: string[];
}) => {
    const { text } = useSellLabels();
    return <details className='sell-details'>
        <summary>{text.settings.title}</summary>
        <div className='sell-details__body'>
            <KeepList workspaceId={workspaceId} itemIds={preferences?.keepItemIds ?? []} />
            <ThresholdEditor workspaceId={workspaceId} current={preferences?.threshold ?? defaults} />
            <AuctionAssumptionsEditor key={`${workspaceId}:${JSON.stringify(preferences?.auctionAssumptions ?? null)}`} workspaceId={workspaceId} current={preferences?.auctionAssumptions} />
            <SellMarketEvidence workspaceId={workspaceId} marketKeys={marketKeys} preferences={preferences} />
        </div>
    </details>;
};
