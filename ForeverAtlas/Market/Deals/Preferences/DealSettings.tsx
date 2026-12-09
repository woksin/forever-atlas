// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { useState } from 'react';
import { Button, Checkbox, Switch } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { formatPrice, parsePrice } from '../../marketFormat';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { computedKinds, confidenceLevels, dealLabel, dealText } from '../dealText';
import { SetDealItemExclusion } from '../Excluding/Excluding';
import { SetDealThresholds } from '../Setting/Setting';
import { ExcludedItemsViewModel, ThresholdEditorViewModel } from './DealSettingsViewModels';
import { DealPreferences } from './Preferences';
import '../deals.css';

const maxProfitCopper = 100_000_000_000;

/** The server defaults, shown until the workspace saves its own thresholds. */
export const defaultThresholds = {
    belowTypicalPercent: 60, maxScanAgeHours: 24, showStale: false, minimumHistorySamples: 6, minimumConfidence: 'medium',
    minimumProfitCopper: 0, kinds: computedKinds,
};

type Thresholds = typeof defaultThresholds;

const wholeBetween = (text: string, minimum: number, maximum: number) =>
    text.trim() !== '' && Number.isInteger(Number(text)) && Number(text) >= minimum && Number(text) <= maximum;

const ThresholdEditor = withViewModel<ThresholdEditorViewModel, { workspaceId: Guid; current: Thresholds }>(ThresholdEditorViewModel, ({ viewModel, props: { workspaceId, current } }) => {
    const { settings, kinds: kindLabels, confidence: confidenceLabels } = useTranslation(dealText);
    const [percent, setPercent] = useState(String(current.belowTypicalPercent));
    const [hours, setHours] = useState(String(current.maxScanAgeHours));
    const [showStale, setShowStale] = useState(current.showStale);
    const [samples, setSamples] = useState(String(current.minimumHistorySamples));
    const [confidence, setConfidence] = useState(current.minimumConfidence);
    // The price parser accepts g/s/c input but not grouping separators.
    const [profit, setProfit] = useState(formatPrice(current.minimumProfitCopper).replace(/,/g, ''));
    const [kinds, setKinds] = useState<string[]>([...current.kinds]);
    const [command] = SetDealThresholds.use();
    const { errors, succeeded } = viewModel.command;
    const busy = viewModel.busy;

    const profitCopper = parsePrice(profit);
    const percentValid = wholeBetween(percent, 1, 99);
    const hoursValid = wholeBetween(hours, 1, 168);
    const samplesValid = wholeBetween(samples, 3, 500);
    const profitValid = profitCopper !== undefined && profitCopper <= maxProfitCopper;
    const valid = percentValid && hoursValid && samplesValid && profitValid;

    const toggleKind = (kind: string, on: boolean) => setKinds(on ? [...kinds.filter(other => other !== kind), kind] : kinds.filter(other => other !== kind));
    const save = () => viewModel.save(command, workspaceId, {
        belowTypicalPercent: Number(percent), maxScanAgeHours: Number(hours), showStale, minimumHistorySamples: Number(samples),
        minimumConfidence: confidence, minimumProfitCopper: profitCopper ?? 0, kinds: computedKinds.filter(kind => kinds.includes(kind)),
    }, settings.saveFailure);

    return <div className='deals-section deals-section--tight'>
        <h3 className='deals-heading deals-heading--3'>{settings.thresholds}</h3>
        <div className='deals-row deals-row--form'>
            <LabeledTextInput label={settings.typical} value={percent} invalid={!percentValid} inputMode='numeric'
                help={settings.typicalHelp} onChange={setPercent} width='260px' />
            <LabeledTextInput label={settings.age} value={hours} invalid={!hoursValid} inputMode='numeric'
                help={settings.ageHelp} onChange={setHours} />
            <LabeledTextInput label={settings.history} value={samples} invalid={!samplesValid} inputMode='numeric'
                help={settings.historyHelp} onChange={setSamples} />
            <LabeledDropdown label={settings.confidence} value={confidence} help={settings.confidenceHelp} onChange={setConfidence} width='180px'
                options={confidenceLevels.map(level => ({ value: level, label: dealLabel(confidenceLabels, level) }))} />
            <LabeledTextInput label={settings.gap} value={profit} invalid={!profitValid}
                help={settings.gapHelp} onChange={setProfit} />
        </div>
        <div className='deals-row deals-row--form'>
            {computedKinds.map(kind => <Checkbox key={kind} label={dealLabel(kindLabels, kind)}
                checked={kinds.includes(kind)} onChange={checked => toggleKind(kind, checked)} />)}
            <Switch checked={showStale} onChange={setShowStale} label={settings.showStale} />
            <Button disabled={busy || !valid} onClick={save}>{settings.save}</Button>
        </div>
        {succeeded && <p className='deals-text' role='status'>{settings.saved}</p>}
        {errors.map(error => <Message key={error} severity='error' text={error} />)}
    </div>;
});

const ExcludedItems = withViewModel<ExcludedItemsViewModel, { workspaceId: Guid; itemIds: number[] }>(ExcludedItemsViewModel, ({ viewModel, props: { workspaceId, itemIds } }) => {
    const { settings } = useTranslation(dealText);
    const format = useMessageFormat();
    const [itemId, setItemId] = useState('');
    const [command] = SetDealItemExclusion.use();
    const { errors } = viewModel.command;
    const busy = viewModel.busy;
    const id = Number(itemId);
    const valid = Number.isInteger(id) && id > 0 && id <= 2147483647;
    const setExcluded = async (item: number, excluded: boolean) => {
        if (await viewModel.setExcluded(command, workspaceId, item, excluded, settings.exclusionFailure) && excluded) setItemId('');
    };
    return <div className='deals-section deals-section--tight'>
        <h3 className='deals-heading deals-heading--3'>{settings.exclusions}</h3>
        <p className='deals-text'>{settings.exclusionsHelp}</p>
        <div className='deals-row deals-row--form'>
            <LabeledTextInput label={settings.itemId} value={itemId} inputMode='numeric' onChange={setItemId} />
            <Button disabled={!valid || busy || itemIds.includes(id)} onClick={() => setExcluded(id, true)}>{settings.addExclusion}</Button>
        </div>
        <div className='deals-row'>
            {itemIds.length === 0 && <p className='deals-text'>{settings.noExclusions}</p>}
            {itemIds.map(item => <Button key={item} size='small' variant='outline' severity='secondary' disabled={busy}
                aria-label={format.fill(settings.excludedItem, { id: item })} label={format.fill(settings.excludedItem, { id: item })}
                onClick={() => setExcluded(item, false)} />)}
        </div>
        {errors.map(error => <Message key={error} severity='error' text={error} />)}
    </div>;
});

/** Deal thresholds and excluded items of the workspace. Saving them recomputes the list. */
export const DealSettings = ({ workspaceId, preferences }: { workspaceId: Guid; preferences?: DealPreferences }) => {
    const { settings } = useTranslation(dealText);
    const thresholds = preferences?.thresholds ?? defaultThresholds;
    return <details className='deals-details'>
        <summary>{settings.title}</summary>
        <div className='deals-section deals-section--loose'>
            <ThresholdEditor key={JSON.stringify(thresholds)} workspaceId={workspaceId} current={thresholds} />
            <ExcludedItems workspaceId={workspaceId} itemIds={preferences?.excludedItemIds ?? []} />
        </div>
    </details>;
};
