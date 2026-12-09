// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import { Button, NumberInput } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { PlanDirectTransfer, type PlanDirectTransferParameters } from './Plan';
import { DirectTransferPlannerViewModel } from './DirectTransferPlannerViewModel';
import type { InventoryOverview } from '../../Holdings/Search/Search';
import { observedLabel } from '../../../Design/Planning';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { inventoryText } from '../../inventoryText';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import '../../inventory.css';

const TransferResult = ({ request, revision }: { request: PlanDirectTransferParameters; revision: string }) => {
    const { transfer: text } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const [result, refresh] = PlanDirectTransfer.use(request);
    useRefreshOn(revision, () => { refresh(request); });
    const plan = result.isReady && result.hasData ? result.data : undefined;
    return (
        <QueryState {...result} hasData={result.hasData}>
            {plan && (plan.refusal ? <div role='alert'><Message severity='warn' live={false} text={plan.refusal} /></div> : <>
                <div role='alert'><Message severity='warn' live={false} text={text.notConfirmed} /></div>
                <p className='inventory-body'>{format.fill(text.reserveShort, { reserve: plan.reserve, shortage: plan.shortage, requested: request.quantity })}</p>
                {plan.recipientMailbox > 0 && <p className='inventory-body'>{format.fill(text.recipientMailbox, { count: plan.recipientMailbox })}</p>}
                {plan.sources.length === 0 && <p className='inventory-body'>{text.noSources}</p>}
                {plan.sources.map(source => <p key={`${source.characterId}:${source.location}`} className='inventory-body'>
                    {format.fill(text.source, { character: source.characterName, location: source.location, quantity: source.observedQuantity, knowledge: source.knowledge, observed: observedLabel(source.observedAt, format.locale) })}
                    {' '}{source.scopeBlockers || text.matchingScope}{source.knowledge !== 'known' ? text.excluded : ''}
                    {source.tentativeQuantity > 0 ? format.fill(text.check, { count: source.tentativeQuantity }) : ''}
                </p>)}
                {plan.omittedSources > 0 && <p className='inventory-body'>{format.fill(text.omitted, { omitted: plan.omittedSources, tentative: plan.omittedTentativeQuantity })}</p>}
            </>)}
        </QueryState>
    );
};

type DirectTransferPlannerProps = {
    workspaceId: Guid; itemId: number; recipients: InventoryOverview['locations']; revision: string;
};

const DirectTransferPlannerView = ({ viewModel, props: { workspaceId, itemId, recipients, revision } }: IViewContext<DirectTransferPlannerViewModel, DirectTransferPlannerProps>) => {
    const { transfer: text } = useTranslation(inventoryText);
    const recipientFieldId = useId();
    const quantityId = useId();
    // React restores controlled inputs at event exit, before Arc's deferred observation.
    const [quantity, setQuantity] = useState<number | null>(() => viewModel.quantity.trim() === '' ? null : Number(viewModel.quantity));
    const recipientId = viewModel.findRecipientId(recipients);
    const request = viewModel.requestFor(recipientId);
    const editQuantity = (value: number | null) => {
        setQuantity(value);
        viewModel.editQuantity(value === null ? '' : String(value));
    };

    return <div className='inventory-grid'>
        <h6 className='inventory-subtitle'>{text.title}</h6>
        <div className='inventory-form-actions inventory-form-actions--start'>
            <div className='inventory-field inventory-field--select'>
                <label className='inventory-field__label' id={`${recipientFieldId}-label`} htmlFor={recipientFieldId}>{text.recipient}</label>
                <Dropdown<string | null> id={recipientFieldId} aria-labelledby={`${recipientFieldId}-label`} placeholder=''
                    value={recipientId ? viewModel.recipient : null} onChange={value => { if (value != null) viewModel.editRecipient(value); }}
                    options={recipients.map(row => ({ value: row.characterId.toString(), label: `${row.characterName} · ${row.characterId.toString().slice(0, 8)}` }))} />
            </div>
            <div className='inventory-field inventory-field--number'>
                <label className='inventory-field__label' htmlFor={quantityId}>{text.quantity}</label>
                <NumberInput id={quantityId} value={quantity} onChange={editQuantity} maximumFractionDigits={20}
                    invalid={!viewModel.isQuantityValid} description={text.quantityHelp} />
            </div>
            <Button disabled={!recipientId || !viewModel.isQuantityValid} onClick={() => viewModel.submit(workspaceId, itemId, recipientId)}>{text.plan}</Button>
        </div>
        {request && <TransferResult request={request} revision={revision} />}
    </div>;
};

export const DirectTransferPlanner = withViewModel(DirectTransferPlannerViewModel, DirectTransferPlannerView);
