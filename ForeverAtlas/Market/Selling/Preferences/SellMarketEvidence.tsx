// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { withViewModel } from '@cratis/arc.react.mvvm';
import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { useSellLabels } from '../useSellLabels';
import { SetSellMarketFees } from '../Fees/Fees';
import { SetObservedVendorPrice } from '../Vendor/Vendor';
import { SellFeeEvidence, SellPreferences } from './Preferences';
import { SellFeesViewModel, SellVendorPricesViewModel } from './SellSettingsViewModels';
import '../Selling.css';

const maxCopper = 100_000_000_000;
const validInteger = (text: string, minimum: number, maximum: number) =>
    text.trim() !== '' && Number.isInteger(Number(text)) && Number(text) >= minimum && Number(text) <= maximum;
const validSource = (text: string) => text.trim().length > 0 && text.trim().length <= 120;

const Fees = withViewModel<SellFeesViewModel, { workspaceId: Guid; market: string; current?: SellFeeEvidence }>(SellFeesViewModel, ({ viewModel, props: { workspaceId, market, current } }) => {
    const { text } = useSellLabels();
    const [cut, setCut] = useState(current ? String(current.cutBasisPoints) : '');
    const [deposit, setDeposit] = useState(current?.depositCopper == null ? '' : String(current.depositCopper));
    const [source, setSource] = useState(current?.source ?? '');
    const [command] = SetSellMarketFees.use();
    const { errors, succeeded } = viewModel.command;
    const busy = viewModel.busy;
    const valid = validInteger(cut, 0, 10000) && (!deposit.trim() || validInteger(deposit, 0, maxCopper)) && validSource(source);
    const save = (remove: boolean) => viewModel.save(command, workspaceId, market, { cut, deposit, source }, remove, text.evidence.fees.failure);
    return <div className='sell-section'>
        <h3 className='sell-heading'>{text.evidence.fees.title}</h3>
        <p className='sell-text'>{text.evidence.fees.note}</p>
        <div className='sell-form sell-form--row'>
            <LabeledTextInput label={text.evidence.fees.cut} value={cut} onChange={setCut} inputMode='numeric' />
            <LabeledTextInput label={text.evidence.fees.deposit} value={deposit} onChange={setDeposit} inputMode='numeric' />
            <LabeledTextInput label={text.evidence.fees.source} value={source} onChange={setSource} />
            <Button variant='outline' disabled={busy || !valid} onClick={() => save(false)}>{text.evidence.fees.save}</Button>
            <Button variant='outline' disabled={busy || !current} onClick={() => save(true)}>{text.evidence.fees.clear}</Button>
        </div>
        {succeeded && <p role='status' className='sell-text'>{text.evidence.fees.updated}</p>}
        {errors.map(error => <Message key={error} severity='error' text={error} />)}
    </div>;
});

const VendorPrices = withViewModel<SellVendorPricesViewModel, { workspaceId: Guid; market: string; preferences?: SellPreferences }>(
    SellVendorPricesViewModel, ({ viewModel, props: { workspaceId, market, preferences } }) => {
    const { text } = useSellLabels();
    const [item, setItem] = useState('');
    const [price, setPrice] = useState('');
    const [source, setSource] = useState('');
    const [command] = SetObservedVendorPrice.use();
    const { errors, succeeded } = viewModel.command;
    const busy = viewModel.busy;
    const current = preferences?.vendorPrices.filter(row => row.market === market) ?? [];
    const valid = validInteger(item, 1, 2147483647) && validInteger(price, 1, maxCopper) && validSource(source);
    const save = (remove: boolean) => viewModel.save(command, workspaceId, market, { item, price, source }, remove, text.evidence.vendor.failure);
    return <div className='sell-section'>
        <h3 className='sell-heading'>{text.evidence.vendor.title}</h3>
        <p className='sell-text'>{text.evidence.vendor.note}</p>
        <div className='sell-form sell-form--row'>
            <LabeledTextInput label={text.evidence.vendor.itemId} value={item} inputMode='numeric' onChange={value => {
                const known = current.find(row => row.itemId === Number(value));
                setItem(value); setPrice(known ? String(known.unitCopper) : ''); setSource(known?.source ?? '');
            }} />
            <LabeledTextInput label={text.evidence.vendor.price} value={price} onChange={setPrice} inputMode='numeric' />
            <LabeledTextInput label={text.evidence.vendor.source} value={source} onChange={setSource} />
            <Button variant='outline' disabled={busy || !valid} onClick={() => save(false)}>{text.evidence.vendor.record}</Button>
            <Button variant='outline' disabled={busy || !current.some(row => row.itemId === Number(item))} onClick={() => save(true)}>{text.evidence.vendor.clear}</Button>
        </div>
        {succeeded && <p role='status' className='sell-text'>{text.evidence.vendor.updated}</p>}
        {errors.map(error => <Message key={error} severity='error' text={error} />)}
    </div>;
    });

export const SellMarketEvidence = ({ workspaceId, marketKeys, preferences }: {
    workspaceId: Guid; marketKeys: string[]; preferences?: SellPreferences;
}) => {
    const { text } = useSellLabels();
    const [selection, setSelection] = useState('');
    const markets = [...new Set([...marketKeys, ...(preferences?.fees ?? []).map(row => row.market), ...(preferences?.vendorPrices ?? []).map(row => row.market)])].sort();
    const market = markets.includes(selection) ? selection : markets[0];
    if (!market) return <p className='sell-text'>{text.evidence.noMarket}</p>;
    return <div className='sell-section sell-section--loose'>
        <LabeledDropdown label={text.evidence.market} value={market} onChange={setSelection} width='min(100%, 320px)'
            options={markets.map(key => ({ value: key, label: key }))} />
        <Fees key={`fees:${market}`} workspaceId={workspaceId} market={market} current={preferences?.fees.find(row => row.market === market)} />
        <VendorPrices key={`vendor:${market}`} workspaceId={workspaceId} market={market} preferences={preferences} />
    </div>;
};
