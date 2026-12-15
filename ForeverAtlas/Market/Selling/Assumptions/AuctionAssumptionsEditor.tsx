// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { RuleHelp } from '../../../RuleHelp/RuleHelp';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useState } from 'react';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { AuctionFeeAssumptions, SetAuctionFeeAssumptions } from './Assumptions';
import { AuctionAssumptionsEditorViewModel } from './AuctionAssumptionsEditorViewModel';
import { auctionAssumptionText } from './auctionAssumptionText';
import '../Selling.css';

const models = ['vendor-value', 'flat', 'none'] as const;
const percent = (value: string) => /^\d+(?:[.,]\d{1,2})?$/.test(value) && Number(value.replace(',', '.')) <= 100;
const basisPoints = (value: string) => Math.round(Number(value.replace(',', '.')) * 100);

export const AuctionAssumptionsEditor = withViewModel<AuctionAssumptionsEditorViewModel, { workspaceId: Guid; current?: AuctionFeeAssumptions }>(
    AuctionAssumptionsEditorViewModel, ({ viewModel, props: { workspaceId, current } }) => {
    const text = useTranslation(auctionAssumptionText);
    const [cut, setCut] = useState(String((current?.cutBasisPoints ?? 500) / 100));
    const [model, setModel] = useState(current?.depositModel ?? 'vendor-value');
    const [rate, setRate] = useState(String((current?.depositBasisPoints ?? 1500) / 100));
    const [flat, setFlat] = useState(String(current?.flatDepositCopper ?? 0));
    const [command] = SetAuctionFeeAssumptions.use();
    const { errors, succeeded } = viewModel.command;
    const busy = viewModel.busy;
    const valid = percent(cut) && (model !== 'vendor-value' || percent(rate)) &&
        (model !== 'flat' || /^\d+$/.test(flat) && Number(flat) <= 100_000_000_000);
    const save = () => viewModel.save(command, workspaceId, {
        cutBasisPoints: basisPoints(cut), depositModel: model,
        depositBasisPoints: model === 'vendor-value' ? basisPoints(rate) : 0, flatDepositCopper: model === 'flat' ? Number(flat) : 0,
    }, text.failure);
    return <div className='sell-stack'>
        <h3 className='sell-heading'>{text.title}<RuleHelp rule='auction-duration-deposit' /></h3>
        <p className='sell-text'>{text.label}. {text.help}</p>
        <div className='sell-form sell-form--row'>
            <LabeledTextInput label={text.cut} value={cut} onChange={setCut} />
            <LabeledDropdown label={text.model} value={model} onChange={setModel}
                options={models.map(value => ({ value, label: text.models[value] }))} />
            {model === 'vendor-value' && <LabeledTextInput label={text.vendorPercent} value={rate} onChange={setRate} />}
            {model === 'flat' && <LabeledTextInput label={text.copper} value={flat} onChange={setFlat} />}
            <Button variant='outline' disabled={busy || !valid} onClick={save}>{text.save}</Button>
        </div>
        {succeeded && <p role='status' className='sell-text'>{text.saved}</p>}
        {errors.map(error => <Message key={error} severity='error' text={error} />)}
    </div>;
    });
