// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, ToggleGroup } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { Guid } from '@cratis/fundamentals';
import { RecordManualTrade } from './Trading';
import { RecordTradeFormViewModel } from './RecordTradeFormViewModel';
import { TradeSide } from '../TradeSide';
import { ReferenceMark } from '../ReferenceMark';
import { parsePrice } from '../../marketFormat';
import { usePortfolioLabels } from '../usePortfolioLabels';
import '../Portfolio.css';

export interface RecordTradeFormProps {
    workspaceId: string;
    marketKey: string;
    /** Items that can be chosen: the ones observed in this market. */
    items: ReferenceMark[];
}

/** Records a purchase or sale the user made in game. Fees are the user's own figure; no cut is assumed. */
export const RecordTradeForm = withViewModel<RecordTradeFormViewModel, RecordTradeFormProps>(RecordTradeFormViewModel, ({ viewModel, props: { workspaceId, marketKey, items } }) => {
    const { text: portfolioLabels, format } = usePortfolioLabels();
    const text = portfolioLabels.trade;
    const [command] = RecordManualTrade.use();
    const [side, setSide] = useState(TradeSide.buy);
    const [itemId, setItemId] = useState('');
    const [quantity, setQuantity] = useState('');
    const [unitPrice, setUnitPrice] = useState('');
    const [fees, setFees] = useState('');
    const [note, setNote] = useState('');
    const { busy, message } = viewModel;

    const item = items.find(candidate => candidate.itemId.toString() === itemId);
    const quantityValue = /^\d+$/.test(quantity.trim()) ? Number(quantity.trim()) : undefined;
    const priceValue = parsePrice(unitPrice);
    const feesValue = fees.trim() ? parsePrice(fees) : 0;
    const quantityInvalid = !!quantity.trim() && (quantityValue === undefined || quantityValue < 1);
    const priceInvalid = !!unitPrice.trim() && (priceValue === undefined || priceValue < 1);
    const feesInvalid = feesValue === undefined;
    const ready = !!item && !!quantityValue && !!priceValue && !quantityInvalid && !priceInvalid && !feesInvalid;

    const record = async (event: FormEvent) => {
        event.preventDefault();
        if (!ready || !item) return;
        const recorded = await viewModel.record(command, {
            workspaceId: Guid.parse(workspaceId), marketKey, itemId: item.itemId, itemName: item.itemName, side,
            quantity: quantityValue!, unitPriceCopper: priceValue!, feesCopper: feesValue ?? 0, note: note.trim() || undefined,
        }, { recorded: side === TradeSide.buy ? text.purchaseRecorded : text.saleRecorded, failed: text.failed, refused: text.refused });
        if (recorded) { setQuantity(''); setUnitPrice(''); setFees(''); setNote(''); }
    };

    return (
        <form onSubmit={record} className='portfolio-section'>
            <p className='portfolio-secondary'>{text.explanation}</p>
            <div className='portfolio-form portfolio-form--row'>
                <ToggleGroup aria-label={text.side} value={String(side)} onChange={next => setSide(Number(next) as TradeSide)}
                    options={[{ value: String(TradeSide.buy), label: text.bought }, { value: String(TradeSide.sell), label: text.sold }]} />
                <LabeledDropdown label={text.item} value={itemId} onChange={setItemId} width='260px'
                    options={[...items].sort((a, b) => a.itemName.localeCompare(b.itemName)).map(candidate => ({
                        value: candidate.itemId.toString(), label: format.fill(text.itemOption, { item: candidate.itemName, id: candidate.itemId }),
                    }))} />
                <LabeledTextInput label={text.quantity} value={quantity} onChange={setQuantity} width='120px' inputMode='numeric'
                    error={quantityInvalid ? text.quantityInvalid : undefined} />
                <LabeledTextInput label={text.unitPrice} placeholder={text.unitPricePlaceholder} value={unitPrice} onChange={setUnitPrice} width='160px'
                    error={priceInvalid ? text.priceInvalid : undefined} />
                <LabeledTextInput label={text.fees} placeholder={text.feesPlaceholder} value={fees} onChange={setFees} width='160px'
                    error={feesInvalid ? text.feesInvalid : undefined} />
                <LabeledTextInput label={text.note} value={note} onChange={setNote} width='200px' maxLength={500} />
                <Button type='submit' disabled={busy || !ready}>{busy ? text.recording : text.record}</Button>
            </div>
            {message && <div role='status'><Message severity={message.severity} text={message.text} live={false} /></div>}
        </form>
    );
});
